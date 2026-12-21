using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;

namespace LLMLocalCloudArena.Services;

public sealed class CloudChatServiceFactory : ICloudChatService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ISettingsRepository _settingsRepository;
    private readonly ILogger<CloudChatServiceFactory> _logger;

    public string ProviderName => string.Empty;

    public CloudChatServiceFactory(
        IHttpClientFactory httpClientFactory,
        ISettingsRepository settingsRepository,
        ILogger<CloudChatServiceFactory> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settingsRepository = settingsRepository;
        _logger = logger;
    }

    public async IAsyncEnumerable<CloudChatChunk> StreamChatAsync(CloudChatPayload payload, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var provider = payload.Provider;

        if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            var key = await _settingsRepository.GetValueAsync("ApiKeys:Gemini");
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("Chave de API Gemini não configurada. Configure em Settings.");

            await foreach (var chunk in StreamGeminiInternalAsync(payload, key, ct))
                yield return chunk;
        }
        else
        {
            var key = await _settingsRepository.GetValueAsync("ApiKeys:OpenRouter");
            if (string.IsNullOrWhiteSpace(key))
                throw new InvalidOperationException("Chave de API OpenRouter não configurada. Configure em Settings.");

            await foreach (var chunk in StreamOpenRouterInternalAsync(payload, key, ct))
                yield return chunk;
        }
    }

    private async IAsyncEnumerable<CloudChatChunk> StreamOpenRouterInternalAsync(
        CloudChatPayload payload, string apiKey,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var (response, reader) = await OpenOpenRouterConnectionAsync(payload, apiKey, ct);

        if (response is null || reader is null)
            yield break;

        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool anyText = false;
        bool doneReached = false;
        double firstChunkSeconds = 0;
        string lastNonEmptyLine = string.Empty;
        CancellationToken capturedCt = ct;

        try
        {
            while (!capturedCt.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(capturedCt);
                if (line is null) break;

                if (line.StartsWith("data: ")) line = line[6..];
                if (string.IsNullOrWhiteSpace(line)) continue;
                if (line == "[DONE]")
                {
                    doneReached = true;
                    break;
                }

                lastNonEmptyLine = line;

                if (line.Contains("reason", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("thought", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("[OpenRouter] Linha com reasoning/thought: {Line}", TruncateForLog(line));
                }

                var chunk = ChatChunkParser.ParseOpenRouterChunk(line);
                if (chunk is not null)
                {
                    if (!string.IsNullOrWhiteSpace(chunk.Reasoning))
                        _logger.LogInformation("[OpenRouter] Reasoning capturado: {Length} chars", chunk.Reasoning.Length);
                    if (!string.IsNullOrEmpty(chunk.Text))
                    {
                        if (!anyText)
                        {
                            anyText = true;
                            firstChunkSeconds = sw.Elapsed.TotalSeconds;
                            _logger.LogInformation("[OpenRouter] Primeiro token após {Seconds:F1}s (modelo {Model}, msgs {Count})",
                                firstChunkSeconds, payload.Model, payload.Messages.Count);
                        }
                    }

                    yield return chunk;
                }
            }
        }
        finally
        {
            sw.Stop();

            if (!anyText)
            {
                _logger.LogWarning("[OpenRouter] Stream terminou sem texto apos {Seconds:F1}s. done={Done}, cancelled={Cancelled}, ttf={TtF:F1}s, ultima linha: {LastLine}",
                    sw.Elapsed.TotalSeconds, doneReached, capturedCt.IsCancellationRequested, firstChunkSeconds, TruncateForLog(lastNonEmptyLine));
            }

            reader.Dispose();
            response.Dispose();
        }
    }

    private async Task<(HttpResponseMessage? Response, System.IO.StreamReader? Reader)> OpenOpenRouterConnectionAsync(
        CloudChatPayload payload, string apiKey, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("OpenRouterChat");

        var requestBody = CloudRequestBodyBuilder.BuildOpenRouterBody(payload);

        var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
        _logger.LogInformation("[OpenRouter] Envio: model={Model}, enableReasoning={EnableReasoning}, msgs={Count}",
            payload.Model, payload.EnableReasoning, payload.Messages.Count);

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat/completions");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Add("HTTP-Referer", "http://localhost");
        request.Headers.Add("X-Title", "LLMLocalCloudArena");
        request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[OpenRouter] Erro de rede ao chamar API.");
            throw new CloudProviderTransientException($"Erro de rede ao comunicar com OpenRouter: {ex.Message}", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var statusCode = response.StatusCode;
            string responseBody;
            try
            {
                responseBody = await response.Content.ReadAsStringAsync(ct);
            }
            finally
            {
                response.Dispose();
            }

            _logger.LogWarning("[OpenRouter] HTTP {StatusCode}: {Body}", (int)statusCode, responseBody);

            if (statusCode == System.Net.HttpStatusCode.NotFound)
            {
                if (string.Equals(payload.Model, "openrouter/free", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException($"OpenRouter: modelo '{payload.Model}' não encontrado. Nenhum modelo gratuito funcionou.");

                _logger.LogWarning("[OpenRouter] Modelo '{Model}' devolveu 404; a tentar openrouter/free.", payload.Model);
                payload.Model = "openrouter/free";
                return await OpenOpenRouterConnectionAsync(payload, apiKey, ct);
            }

            if (statusCode == System.Net.HttpStatusCode.TooManyRequests)
                throw new CloudProviderTransientException("OpenRouter: limite de requisições excedido (429). Aguarde alguns minutos e tente novamente.");

            if (statusCode == System.Net.HttpStatusCode.BadRequest && payload.EnableReasoning && IsReasoningErrorResponse(responseBody))
                throw new CloudModelReasoningUnsupportedException(
                    $"OpenRouter: o modelo '{payload.Model}' não suporta reasoning. {TruncateForLog(responseBody, 300)}");

            throw new InvalidOperationException($"OpenRouter: erro HTTP {(int)statusCode}: {responseBody}");
        }

        try
        {
            var stream = await response.Content.ReadAsStreamAsync(ct);
            return (response, new System.IO.StreamReader(stream, System.Text.Encoding.UTF8));
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private async IAsyncEnumerable<CloudChatChunk> StreamGeminiInternalAsync(
        CloudChatPayload payload, string apiKey,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var (response, reader) = await OpenGeminiConnectionAsync(payload, apiKey, ct);

        if (response is null || reader is null)
            yield break;

        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool anyText = false;
        double firstChunkSeconds = 0;
        string lastNonEmptyLine = string.Empty;
        CancellationToken capturedCt = ct;

        try
        {
            while (!capturedCt.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(capturedCt);
                if (line is null) break;

                if (line.StartsWith("data: ")) line = line[6..];
                if (string.IsNullOrWhiteSpace(line)) continue;

                lastNonEmptyLine = line;

                if (line.Contains("reason", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("thought", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("[Gemini] Linha com reasoning/thought: {Line}", TruncateForLog(line));
                }

                var chunk = ChatChunkParser.ParseGeminiChunk(line);
                if (chunk is not null)
                {
                    if (!string.IsNullOrWhiteSpace(chunk.Reasoning))
                        _logger.LogInformation("[Gemini] Reasoning capturado: {Length} chars", chunk.Reasoning.Length);
                    if (!string.IsNullOrEmpty(chunk.Text))
                    {
                        if (!anyText)
                        {
                            anyText = true;
                            firstChunkSeconds = sw.Elapsed.TotalSeconds;
                            _logger.LogInformation("[Gemini] Primeiro token após {Seconds:F1}s (modelo {Model}, msgs {Count})",
                                firstChunkSeconds, payload.Model, payload.Messages.Count);
                        }
                    }

                    yield return chunk;
                }
            }
        }
        finally
        {
            sw.Stop();

            if (!anyText)
            {
                _logger.LogWarning("[Gemini] Stream terminou sem texto após {Seconds:F1}s. cancelled={Cancelled}, ttf={TtF:F1}s, ultima linha: {LastLine}",
                    sw.Elapsed.TotalSeconds, capturedCt.IsCancellationRequested, firstChunkSeconds, TruncateForLog(lastNonEmptyLine));
            }

            reader.Dispose();
            response.Dispose();
        }
    }

    private async Task<(HttpResponseMessage? Response, System.IO.StreamReader? Reader)> OpenGeminiConnectionAsync(
        CloudChatPayload payload, string apiKey, CancellationToken ct)
    {
        var client = _httpClientFactory.CreateClient("GeminiChat");

        var contents = payload.Messages
            .Where(m => m.Role != "system")
            .Select(m => new
            {
                role = m.Role == "assistant" ? "model" : m.Role,
                parts = new[] { new { text = m.Content } }
            })
            .ToArray();

        var systemInstruction = payload.Messages
            .Where(m => m.Role == "system")
            .Select(m => new { parts = new[] { new { text = m.Content } } })
            .FirstOrDefault();

        var requestBody = new
        {
            contents,
            systemInstruction,
            generationConfig = CloudRequestBodyBuilder.BuildGeminiGenerationConfig(payload)
        };

        var model = string.IsNullOrWhiteSpace(payload.Model) ? "gemini-flash-latest" : payload.Model;
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:streamGenerateContent?alt=sse&key={Uri.EscapeDataString(apiKey)}";

        var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
        _logger.LogInformation("[Gemini] Envio: model={Model}, enableReasoning={EnableReasoning}, msgs={Count}",
            model, payload.EnableReasoning, payload.Messages.Count);
        using var contentReq = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = contentReq;

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "[Gemini] Erro de rede ao chamar API.");
            throw new CloudProviderTransientException($"Erro de rede ao comunicar com Gemini: {ex.Message}", ex);
        }

        if (!response.IsSuccessStatusCode)
        {
            var statusCode = response.StatusCode;
            string responseBody;
            try
            {
                responseBody = await response.Content.ReadAsStringAsync(ct);
            }
            finally
            {
                response.Dispose();
            }

            _logger.LogWarning("[Gemini] HTTP {StatusCode}: {Body}", (int)statusCode, responseBody);

            if (statusCode == System.Net.HttpStatusCode.NotFound)
                throw new InvalidOperationException($"Gemini: modelo '{model}' não encontrado ou URL incorreta.");

            if (statusCode == System.Net.HttpStatusCode.TooManyRequests)
                throw new CloudProviderTransientException("Gemini: limite de requisições excedido (429). Aguarde alguns minutos e tente novamente.");

            if (statusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                throw new CloudProviderTransientException("Gemini está temporariamente indisponível (503). Tente novamente mais tarde.");

            if (statusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.Forbidden)
                throw new InvalidOperationException("Gemini: chave de API inválida ou sem permissões.");

            if (statusCode == System.Net.HttpStatusCode.BadRequest && payload.EnableReasoning && IsReasoningErrorResponse(responseBody))
                throw new CloudModelReasoningUnsupportedException(
                    $"Gemini: o modelo '{model}' não suporta reasoning. {TruncateForLog(responseBody, 300)}");

            throw new InvalidOperationException($"Gemini: erro HTTP {(int)statusCode}: {responseBody}");
        }

        try
        {
            var stream = await response.Content.ReadAsStreamAsync(ct);
            return (response, new System.IO.StreamReader(stream, System.Text.Encoding.UTF8));
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static bool IsReasoningErrorResponse(string body)
    {
        if (string.IsNullOrEmpty(body)) return false;
        return body.Contains("reasoning", StringComparison.OrdinalIgnoreCase)
            || body.Contains("thinking", StringComparison.OrdinalIgnoreCase);
    }

    private static string TruncateForLog(string value, int max = 500)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value.Length <= max ? value : value[..max] + "...(truncado)";
    }
}
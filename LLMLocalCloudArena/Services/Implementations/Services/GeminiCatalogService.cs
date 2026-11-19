using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LLMLocalCloudArena.Services.Implementations.Services;

/// <summary>
/// Catálogo de modelos do Gemini obtido em tempo real a partir da API oficial
/// (<c>GET /v1beta/models</c>), com cache em memória para evitar pedidos repetidos.
/// Fonte de verdade para a janela de contexto e para a lista de modelos de fallback,
/// substituindo as listas hard-coded que ficavam desatualizadas quando o provider
/// descontinuava ou lançava modelos.
/// </summary>
/// <remarks>
/// A listagem da API inclui modelos que já não respondem (a Google remove-os do serviço
/// mas mantém-nos listados), por isso cada candidato de fallback é confirmado com uma
/// chamada real antes de entrar na lista.
/// </remarks>
public class GeminiCatalogService : IGeminiCatalogService
{
    private const string ModelsUrl = "https://generativelanguage.googleapis.com/v1beta/models";
    private const string ChaveApiGemini = "ApiKeys:Gemini";
    private const int PageSize = 200;
    private const int MaxModelosFallback = 5;

    /// <summary>Pedido mínimo só para confirmar que o modelo responde (1 token de saída).</summary>
    private const string CorpoVerificacao = """{"contents":[{"parts":[{"text":"ping"}]}],"generationConfig":{"maxOutputTokens":1}}""";

    /// <summary>Cache com validade curta (serve pedidos dentro da janela de 1h).</summary>
    private const string CacheFresco = "GeminiCatalog:Fresco";

    /// <summary>Cópia sem expiração, usada como último recurso quando a API falha.</summary>
    private const string CacheUltimoConhecido = "GeminiCatalog:UltimoConhecido";

    /// <summary>Lista de fallback já verificada (evita repetir as chamadas de verificação).</summary>
    private const string CacheFallbackVerificado = "GeminiCatalog:FallbackVerificado";

    private static readonly TimeSpan TtlCache = TimeSpan.FromHours(1);

    /// <summary>Só modelos Flash versionados de texto (exclui image/tts/preview/aliases -latest).</summary>
    private static readonly Regex ModeloFallbackRegex = new(
        @"^gemini-(?<major>\d+)(?:\.(?<minor>\d+))?-flash(?:-lite)?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly ISettingsRepository _settingsRepository;
    private readonly IMemoryCache _cache;
    private readonly ILogger<GeminiCatalogService> _logger;

    public GeminiCatalogService(
        HttpClient httpClient,
        ISettingsRepository settingsRepository,
        IMemoryCache cache,
        ILogger<GeminiCatalogService> logger)
    {
        _httpClient = httpClient;
        _settingsRepository = settingsRepository;
        _cache = cache;
        _logger = logger;
    }

    public async Task<IReadOnlyDictionary<string, int>> GetContextLengthsAsync(CancellationToken cancellationToken = default)
    {
        var modelos = await ObterCatalogoAsync(cancellationToken);

        return modelos
            .Where(EhModeloDeContexto)
            .GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().ContextLength, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<GeminiCatalogModel>> GetChatModelsAsync(CancellationToken cancellationToken = default)
        => await ObterCandidatosChatAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetChatCandidateModelsAsync(CancellationToken cancellationToken = default)
        => (await ObterCandidatosChatAsync(cancellationToken)).Select(m => m.Id).ToList();

    /// <summary>
    /// Candidatos de chat do catálogo: os Flash versionados mais recentes (máx. 5), por ordem de
    /// preferência. É a lista que a app usa para o Gemini e a que a UI mostra. Sem sondagens.
    /// </summary>
    private async Task<List<GeminiCatalogModel>> ObterCandidatosChatAsync(CancellationToken cancellationToken)
    {
        var modelos = await ObterCatalogoAsync(cancellationToken);

        return modelos
            .Where(EhModeloFallbackChat)
            .DistinctBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .OrderBy(m => m, Comparer<GeminiCatalogModel>.Create(CompararFallbackChat))
            .Take(MaxModelosFallback)
            .ToList();
    }

    public async Task<IReadOnlyList<string>> GetChatFallbackModelsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(CacheFallbackVerificado, out List<string>? jaVerificado) && jaVerificado is not null)
            return jaVerificado;

        // A listagem da API inclui modelos que já não respondem, por isso cada candidato é confirmado
        // com uma chamada real antes de entrar na lista de fallback.
        var candidatos = await GetChatCandidateModelsAsync(cancellationToken);
        if (candidatos.Count == 0)
            return candidatos;

        var chave = await ObterChaveApiAsync();
        var verificados = await VerificarDisponibilidadeAsync(candidatos, chave, cancellationToken);

        _cache.Set(CacheFallbackVerificado, verificados, TtlCache);
        return verificados;
    }

    /// <summary>
    /// Ignora o que está em cache e volta a consultar a API (listagem + verificação), para o caso
    /// de a Google ter descontinuado ou lançado modelos entretanto. O "último conhecido bom"
    /// mantém-se, para o caso de a API estar inacessível.
    /// </summary>
    public async Task<IReadOnlyList<string>> RefreshChatFallbackModelsAsync(CancellationToken cancellationToken = default)
    {
        _cache.Remove(CacheFresco);
        _cache.Remove(CacheFallbackVerificado);

        return await GetChatFallbackModelsAsync(cancellationToken);
    }

    /// <summary>
    /// Confirma com uma chamada real mínima se um modelo responde. Usado para verificar um modelo
    /// específico (ex.: o gravado nas Settings) que não faz parte da lista de fallback.
    /// </summary>
    public async Task<bool> ModeloRespondeAsync(string modelId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(modelId))
            return false;

        var chave = await ObterChaveApiAsync();
        var (_, disponivel) = await VerificarModeloAsync(modelId.Trim(), chave, cancellationToken);

        return disponivel;
    }

    /// <summary>
    /// Confirma, com uma chamada real mínima a cada candidato, quais respondem.
    /// Modelos removidos pela Google continuam listados no endpoint mas devolvem 404 —
    /// e não devem ocupar um lugar na lista de fallback.
    /// </summary>
    private async Task<List<string>> VerificarDisponibilidadeAsync(
        IReadOnlyList<string> candidatos, string apiKey, CancellationToken cancellationToken)
    {
        var tarefas = candidatos.Select(id => VerificarModeloAsync(id, apiKey, cancellationToken));
        var resultados = await Task.WhenAll(tarefas);

        return resultados
            .Where(r => r.Disponivel)
            .Select(r => r.Id)
            .ToList();
    }

    private async Task<(string Id, bool Disponivel)> VerificarModeloAsync(
        string id, string apiKey, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{ModelsUrl}/{Uri.EscapeDataString(id)}:generateContent");
            request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);
            request.Content = new StringContent(CorpoVerificacao, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);

            var disponivel = !IndicaModeloIndisponivel(response.StatusCode);
            if (!disponivel)
                _logger.LogInformation("Modelo Gemini {Model} excluído dos candidatos (HTTP {Status}).", id, (int)response.StatusCode);

            return (id, disponivel);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Sem resposta não se condena o modelo: mantém-se como candidato.
            _logger.LogWarning(ex, "Não foi possível verificar o modelo Gemini {Model}; mantido como candidato.", id);
            return (id, true);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // O timeout do HttpClient (não um cancelamento do chamador) também não condena o modelo.
            _logger.LogWarning("A verificação do modelo Gemini {Model} excedeu o tempo; mantido como candidato.", id);
            return (id, true);
        }
    }

    /// <summary>
    /// A API só "condena" o modelo quando o erro é do lado do pedido/permissão (4xx),
    /// exceto 408/429, que são transitórios. 5xx é indisponibilidade temporária.
    /// </summary>
    internal static bool IndicaModeloIndisponivel(HttpStatusCode status)
    {
        var codigo = (int)status;
        if (codigo is 408 or 429)
            return false;

        return codigo is >= 400 and < 500;
    }

    private async Task<string> ObterChaveApiAsync()
    {
        var chave = await _settingsRepository.GetValueAsync(ChaveApiGemini);
        if (string.IsNullOrWhiteSpace(chave))
            throw new ChaveApiGeminiEmFaltaException("Chave de API Gemini não configurada. Configure em Settings.");

        return chave!;
    }

    private async Task<List<GeminiCatalogModel>> ObterCatalogoAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(CacheFresco, out List<GeminiCatalogModel>? emCache) && emCache is not null)
            return emCache;

        try
        {
            var chave = await ObterChaveApiAsync();
            var modelos = await ObterModelosDaApiAsync(chave, cancellationToken);

            _cache.Set(CacheFresco, modelos, TtlCache);
            _cache.Set(CacheUltimoConhecido, modelos);

            return modelos;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Não foi possível obter catálogo Gemini.");

            if (_cache.TryGetValue(CacheUltimoConhecido, out List<GeminiCatalogModel>? anterior) && anterior is not null)
                return anterior;

            throw;
        }
    }

    private async Task<List<GeminiCatalogModel>> ObterModelosDaApiAsync(string apiKey, CancellationToken cancellationToken)
    {
        var modelos = new List<GeminiCatalogModel>();

        string? url = $"{ModelsUrl}?pageSize={PageSize}";
        while (!string.IsNullOrWhiteSpace(url))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.TryAddWithoutValidation("x-goog-api-key", apiKey);

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            modelos.AddRange(MapearModelosDoJson(json));

            var nextPageToken = LerNextPageToken(json);
            url = string.IsNullOrWhiteSpace(nextPageToken)
                ? null
                : $"{ModelsUrl}?pageSize={PageSize}&pageToken={Uri.EscapeDataString(nextPageToken)}";
        }

        return modelos;
    }

    /// <summary>Projeta a resposta da API (<c>{ "models": [...] }</c>) na lista de modelos.</summary>
    internal static List<GeminiCatalogModel> MapearModelosDoJson(string json)
    {
        var modelos = new List<GeminiCatalogModel>();
        if (string.IsNullOrWhiteSpace(json))
            return modelos;

        JsonDocument documento;
        try
        {
            documento = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            return modelos;
        }

        using (documento)
        {
            if (!documento.RootElement.TryGetProperty("models", out var lista) || lista.ValueKind != JsonValueKind.Array)
                return modelos;

            foreach (var entrada in lista.EnumerateArray())
            {
                var nome = LerTexto(entrada, "name");
                if (string.IsNullOrWhiteSpace(nome))
                    continue;

                modelos.Add(new GeminiCatalogModel
                {
                    Id = NormalizarId(nome),
                    DisplayName = LerTexto(entrada, "displayName"),
                    Version = LerTexto(entrada, "version"),
                    ContextLength = LerInteiro(entrada, "inputTokenLimit"),
                    SuportaGenerateContent = SuportaGenerateContent(entrada)
                });
            }

            return modelos;
        }
    }

    internal static string? LerNextPageToken(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var documento = JsonDocument.Parse(json);
            return documento.RootElement.TryGetProperty("nextPageToken", out var token)
                ? token.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static string NormalizarId(string? nome)
        => string.IsNullOrWhiteSpace(nome) ? string.Empty : nome.Replace("models/", string.Empty, StringComparison.OrdinalIgnoreCase);

    internal static bool EhModeloDeContexto(GeminiCatalogModel modelo)
        => modelo.SuportaGenerateContent && modelo.ContextLength > 0;

    internal static bool EhModeloFallbackChat(GeminiCatalogModel modelo)
        => modelo.SuportaGenerateContent && ModeloFallbackRegex.IsMatch(modelo.Id);

    /// <summary>Ordena por versão descendente; dentro da mesma versão, o não-lite vem primeiro.</summary>
    internal static int CompararFallbackChat(GeminiCatalogModel a, GeminiCatalogModel b)
    {
        var (majorA, minorA, liteA) = AnalisarId(a.Id);
        var (majorB, minorB, liteB) = AnalisarId(b.Id);

        if (majorA != majorB) return majorB.CompareTo(majorA);
        if (minorA != minorB) return minorB.CompareTo(minorA);
        if (liteA != liteB) return liteA ? 1 : -1;

        return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);
    }

    private static (int Major, int Minor, bool Lite) AnalisarId(string id)
    {
        var match = ModeloFallbackRegex.Match(id);
        if (!match.Success)
            return (0, 0, false);

        var major = int.Parse(match.Groups["major"].Value);
        var minor = match.Groups["minor"].Success ? int.Parse(match.Groups["minor"].Value) : 0;
        var lite = id.EndsWith("-lite", StringComparison.OrdinalIgnoreCase);

        return (major, minor, lite);
    }

    private static string LerTexto(JsonElement entrada, string propriedade)
        => entrada.TryGetProperty(propriedade, out var valor) && valor.ValueKind == JsonValueKind.String
            ? valor.GetString() ?? string.Empty
            : string.Empty;

    private static int LerInteiro(JsonElement entrada, string propriedade)
        => entrada.TryGetProperty(propriedade, out var valor) && valor.TryGetInt32(out var numero)
            ? numero
            : 0;

    private static bool SuportaGenerateContent(JsonElement entrada)
    {
        if (!entrada.TryGetProperty("supportedGenerationMethods", out var metodos) || metodos.ValueKind != JsonValueKind.Array)
            return false;

        return metodos.EnumerateArray().Any(m =>
            string.Equals(m.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase));
    }
}

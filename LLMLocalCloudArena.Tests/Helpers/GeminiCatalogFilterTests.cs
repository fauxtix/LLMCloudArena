using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Net;

namespace LLMLocalCloudArena.Tests.Helpers;

public class GeminiCatalogFilterTests
{
    /// <summary>
    /// Excerto real da resposta de <c>GET /v1beta/models</c> (out/2026), incluindo casos a excluir.
    /// </summary>
    private const string JsonApi = """
    {
      "models": [
        { "name": "models/gemini-3.8-flash", "displayName": "Gemini 3.8 Flash", "version": "3.0", "inputTokenLimit": 1048576, "outputTokenLimit": 65536, "supportedGenerationMethods": ["generateContent", "countTokens"] },
        { "name": "models/gemini-3.7-flash", "displayName": "Gemini 3.7 Flash", "version": "3.7-flash-08-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.6-flash", "displayName": "Gemini 3.6 Flash", "version": "3.6-flash-07-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.5-flash", "displayName": "Gemini 3.5 Flash", "version": "3.5-flash-05-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.5-flash-lite", "displayName": "Gemini 3.5 Flash-Lite", "version": "3.5-flash-lite-07-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.1-flash-lite", "displayName": "Gemini 3.1 Flash-Lite", "version": "3.1-flash-lite-05-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-2.5-flash", "displayName": "Gemini 2.5 Flash", "version": "2.5-flash", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-flash-latest", "displayName": "Gemini Flash Latest", "version": "Gemini Flash Latest", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3-flash-preview", "displayName": "Gemini 3 Flash Preview", "version": "3-flash-preview-12-2025", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-2.5-flash-image", "displayName": "Nano Banana", "version": "2.5-flash-image", "inputTokenLimit": 32768, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.8-flash-tts", "displayName": "Gemini 3.8 Flash TTS", "version": "3.8-flash-tts", "inputTokenLimit": 8192, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-3.1-pro-preview", "displayName": "Gemini 3.1 Pro", "version": "3.1-pro-preview-01-2026", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemini-4-argon", "displayName": "Gemini 4 Argon", "version": "3.0", "inputTokenLimit": 1048576, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/gemma-4-31b-it", "displayName": "Gemma 4 31B", "version": "4.0", "inputTokenLimit": 262144, "supportedGenerationMethods": ["generateContent"] },
        { "name": "models/embedding-001", "displayName": "Embedding 001", "version": "001", "inputTokenLimit": 2048, "supportedGenerationMethods": ["embedContent"] }
      ]
    }
    """;

    [Fact]
    public void MapearModelosDoJson_RemovePrefixoERelativamenteOsCampos()
    {
        var modelos = GeminiCatalogService.MapearModelosDoJson(JsonApi);

        var flash = Assert.Single(modelos, m => m.Id == "gemini-3.8-flash");
        Assert.Equal("Gemini 3.8 Flash", flash.DisplayName);
        Assert.Equal(1_048_576, flash.ContextLength);
        Assert.True(flash.SuportaGenerateContent);
    }

    [Fact]
    public void MapearModelosDoJson_ModeloSemGenerateContent_NaoSuporta()
    {
        var modelos = GeminiCatalogService.MapearModelosDoJson(JsonApi);

        var embedding = Assert.Single(modelos, m => m.Id == "embedding-001");
        Assert.False(embedding.SuportaGenerateContent);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{ \"models\": [] }")]
    [InlineData("{\"modelos\": [{\"name\": \"models/x\"}]}")]
    public void MapearModelosDoJson_RespostaVaziaOuInvalida_DevolveListaVazia(string json)
    {
        Assert.Empty(GeminiCatalogService.MapearModelosDoJson(json));
    }

    [Fact]
    public void MapearModelosDoJson_EntradaSemNome_EIgnorada()
    {
        Assert.Empty(GeminiCatalogService.MapearModelosDoJson("{\"models\":[{\"inputTokenLimit\":1024}]}"));
    }

    [Fact]
    public void LerNextPageToken_ComToken_DevolveToken()
        => Assert.Equal("abc123", GeminiCatalogService.LerNextPageToken("{\"nextPageToken\":\"abc123\"}"));

    [Fact]
    public void LerNextPageToken_SemToken_DevolveNulo()
        => Assert.Null(GeminiCatalogService.LerNextPageToken("{\"models\":[]}"));

    [Theory]
    [InlineData("gemini-3.8-flash", true)]
    [InlineData("gemini-2.5-flash-image", true)]
    [InlineData("embedding-001", false)]
    public void EhModeloDeContexto_SuportaGenerateContentComLimite(string id, bool esperado)
    {
        var modelo = new GeminiCatalogModel { Id = id, ContextLength = id == "embedding-001" ? 0 : 32768, SuportaGenerateContent = id != "embedding-001" };

        Assert.Equal(esperado, GeminiCatalogService.EhModeloDeContexto(modelo));
    }

    [Fact]
    public void EhModeloDeContexto_LimiteZero_NaoServe()
    {
        var modelo = new GeminiCatalogModel { Id = "gemini-3.8-flash", ContextLength = 0, SuportaGenerateContent = true };

        Assert.False(GeminiCatalogService.EhModeloDeContexto(modelo));
    }

    [Theory]
    [InlineData("gemini-3.8-flash", true)]
    [InlineData("gemini-3.5-flash-lite", true)]
    [InlineData("gemini-2.5-flash", true)]
    [InlineData("gemini-3.1-flash-lite", true)]
    [InlineData("gemini-flash-latest", false)]
    [InlineData("gemini-3-flash-preview", false)]
    [InlineData("gemini-2.5-flash-image", false)]
    [InlineData("gemini-3.8-flash-tts", false)]
    [InlineData("gemini-3.1-pro-preview", false)]
    [InlineData("gemini-4-argon", false)]
    [InlineData("gemma-4-31b-it", false)]
    [InlineData("lyria-3.5", false)]
    [InlineData("", false)]
    public void EhModeloFallbackChat_SomenteFlashVersionado(string id, bool esperado)
    {
        var modelo = new GeminiCatalogModel { Id = id, ContextLength = 1_048_576, SuportaGenerateContent = true };

        Assert.Equal(esperado, GeminiCatalogService.EhModeloFallbackChat(modelo));
    }

    [Fact]
    public void OrdenarFallback_MaisRecentePrimeiro_LiteDepoisDoNaoLite()
    {
        var modelos = GeminiCatalogService.MapearModelosDoJson(JsonApi)
            .Where(GeminiCatalogService.EhModeloFallbackChat)
            .OrderBy(m => m, Comparer<GeminiCatalogModel>.Create(GeminiCatalogService.CompararFallbackChat))
            .Select(m => m.Id)
            .ToList();

        Assert.Equal(
            new[] { "gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash", "gemini-3.5-flash", "gemini-3.5-flash-lite", "gemini-3.1-flash-lite", "gemini-2.5-flash" },
            modelos);
    }

    [Fact]
    public async Task GetContextLengthsAsync_DevolveModelosDeGeracao()
    {
        var (servico, _, _) = CriarServico(JsonApi);

        var contextos = await servico.GetContextLengthsAsync();

        Assert.Equal(1_048_576, contextos["gemini-3.8-flash"]);
        Assert.Equal(32_768, contextos["gemini-2.5-flash-image"]);
        Assert.False(contextos.ContainsKey("embedding-001"));
    }

    [Fact]
    public async Task GetChatModelsAsync_DevolveOsModelosQueAAppUsa_SemSondagens()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        var modelos = await servico.GetChatModelsAsync();

        // Só os modelos que a app usa para o Gemini (candidatos Flash versionados, máx. 5), por ordem de preferência.
        Assert.Equal(
            new[] { "gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash", "gemini-3.5-flash", "gemini-3.5-flash-lite" },
            modelos.Select(m => m.Id));
        Assert.Equal(0, handler.ChamadasDeVerificacao);
    }

    [Fact]
    public async Task ObterCatalogo_EnviaChaveNoHeaderEPageSize()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        await servico.GetContextLengthsAsync();

        Assert.NotNull(handler.UltimoPedido);
        Assert.True(handler.UltimoPedido!.Headers.TryGetValues("x-goog-api-key", out var valores));
        Assert.Equal("chave-teste", Assert.Single(valores!));
        Assert.Contains($"pageSize={200}", handler.UltimoPedido.RequestUri!.ToString());
    }

    [Fact]
    public async Task ObterCatalogo_SegundaChamada_UsaCache()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        await servico.GetContextLengthsAsync();
        await servico.GetChatFallbackModelsAsync();

        Assert.Equal(1, handler.ChamadasDeCatalogo);
    }

    [Fact]
    public async Task GetContextLengthsAsync_SemChave_LancaExcecao()
    {
        var (servico, _, _) = CriarServico(JsonApi, chave: null);

        await Assert.ThrowsAsync<ChaveApiGeminiEmFaltaException>(() => servico.GetContextLengthsAsync());
    }

    [Fact]
    public async Task GetContextLengthsAsync_ApiFalhaSemCache_LancaExcecao()
    {
        var (servico, _, _) = CriarServico("{}", estado: HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(() => servico.GetContextLengthsAsync());
    }

    [Fact]
    public async Task GetChatFallbackModelsAsync_TodosRespondem_DevolveOsCincoMaisRecentes()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        var fallback = await servico.GetChatFallbackModelsAsync();

        Assert.Equal(
            new[] { "gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash", "gemini-3.5-flash", "gemini-3.5-flash-lite" },
            fallback);
        Assert.Equal(5, handler.ChamadasDeVerificacao);
    }

    [Fact]
    public async Task GetChatFallbackModelsAsync_ModeloRemovido_NaoEntraNaLista()
    {
        // gemini-3.7-flash responde 404 (removido, mas ainda listado pela API).
        var (servico, _, _) = CriarServico(JsonApi, indisponiveis: new[] { "gemini-3.7-flash" });

        var fallback = await servico.GetChatFallbackModelsAsync();

        Assert.Equal(
            new[] { "gemini-3.8-flash", "gemini-3.6-flash", "gemini-3.5-flash", "gemini-3.5-flash-lite" },
            fallback);
        Assert.DoesNotContain("gemini-3.7-flash", fallback);
    }

    [Fact]
    public async Task GetChatFallbackModelsAsync_ModeloThrottled_MantemSeCandidato()
    {
        var (servico, _, _) = CriarServico(
            JsonApi,
            respostasEspecificas: new Dictionary<string, HttpStatusCode>
            {
                ["gemini-3.8-flash"] = HttpStatusCode.TooManyRequests,
                ["gemini-3.7-flash"] = HttpStatusCode.ServiceUnavailable
            });

        var fallback = await servico.GetChatFallbackModelsAsync();

        Assert.Contains("gemini-3.8-flash", fallback);
        Assert.Contains("gemini-3.7-flash", fallback);
        Assert.Equal(5, fallback.Count);
    }

    [Fact]
    public async Task GetChatFallbackModelsAsync_SegundaChamada_NaoRepeteVerificacao()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        await servico.GetChatFallbackModelsAsync();
        await servico.GetChatFallbackModelsAsync();

        Assert.Equal(5, handler.ChamadasDeVerificacao);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, true)]
    [InlineData(HttpStatusCode.Forbidden, true)]
    [InlineData(HttpStatusCode.Unauthorized, true)]
    [InlineData(HttpStatusCode.BadRequest, true)]
    [InlineData(HttpStatusCode.TooManyRequests, false)]
    [InlineData(HttpStatusCode.RequestTimeout, false)]
    [InlineData(HttpStatusCode.ServiceUnavailable, false)]
    [InlineData(HttpStatusCode.InternalServerError, false)]
    [InlineData(HttpStatusCode.OK, false)]
    public void IndicaModeloIndisponivel_ApenasErrosDeModeloOuPermissao(HttpStatusCode status, bool esperado)
        => Assert.Equal(esperado, GeminiCatalogService.IndicaModeloIndisponivel(status));

    [Fact]
    public async Task RefreshChatFallbackModelsAsync_IgnoraCacheEAdotaModelosNovos()
    {
        // 1ª consulta: lista atual. 2ª consulta (após refresh): a Google já só lista o modelo novo.
        var (servico, handler, _) = CriarServico(
            JsonApi,
            jsonsPorChamada: new[] { JsonApi, JsonApiComModeloNovo });

        var inicial = await servico.GetChatFallbackModelsAsync();
        Assert.Equal("gemini-3.8-flash", inicial[0]);

        var atualizado = await servico.RefreshChatFallbackModelsAsync();

        Assert.Equal(new[] { "gemini-4.0-flash" }, atualizado);
        Assert.Equal(2, handler.ChamadasDeCatalogo);
        Assert.Equal(6, handler.ChamadasDeVerificacao); // 5 da 1ª consulta + 1 da atualização
    }

    [Fact]
    public async Task RefreshChatFallbackModelsAsync_SemModelos_DevolveListaVazia()
    {
        // Depois de atualizar, nada casa com o filtro; a App mantém a lista anterior (não é apagada).
        var (servico, _, _) = CriarServico(
            JsonApi,
            jsonsPorChamada: new[] { JsonApi, """{"models":[{"name":"models/gemini-4-argon","inputTokenLimit":1048576,"supportedGenerationMethods":["generateContent"]}]}""" });

        await servico.GetChatFallbackModelsAsync();
        var atualizado = await servico.RefreshChatFallbackModelsAsync();

        Assert.Empty(atualizado);
    }

    [Theory]
    [InlineData("gemini-3.8-flash", true)]
    [InlineData("gemini-2.5-flash-lite", false)]
    public async Task ModeloRespondeAsync_ConfirmaComChamadaReal(string id, bool esperado)
    {
        var (servico, _, _) = CriarServico(JsonApi, indisponiveis: new[] { "gemini-2.5-flash-lite" });

        Assert.Equal(esperado, await servico.ModeloRespondeAsync(id));
    }

    [Fact]
    public async Task ModeloRespondeAsync_IdVazio_NaoChamaAApi()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        Assert.False(await servico.ModeloRespondeAsync("   "));
        Assert.Equal(0, handler.ChamadasDeVerificacao);
    }

    [Fact]
    public async Task GetChatCandidateModelsAsync_DevolveCandidatosSemSondagens()
    {
        var (servico, handler, _) = CriarServico(JsonApi);

        var candidatos = await servico.GetChatCandidateModelsAsync();

        Assert.Equal(
            new[] { "gemini-3.8-flash", "gemini-3.7-flash", "gemini-3.6-flash", "gemini-3.5-flash", "gemini-3.5-flash-lite" },
            candidatos);
        Assert.Equal(0, handler.ChamadasDeVerificacao);
    }

    [Fact]
    public async Task GetChatFallbackModelsAsync_VerificacaoExcedeTempo_MantemCandidato()
    {
        // gemini-3.8-flash não responde dentro do tempo: o HttpClient atinge o seu Timeout e cancela.
        // Isso não pode condenar o modelo (nem rebentar a lista toda).
        var (servico, _, _) = CriarServico(
            JsonApi,
            comAtraso: new[] { "gemini-3.8-flash" },
            timeout: TimeSpan.FromMilliseconds(100));

        var fallback = await servico.GetChatFallbackModelsAsync();

        Assert.Contains("gemini-3.8-flash", fallback);
        Assert.Equal(5, fallback.Count);
    }

    private const string JsonApiComModeloNovo = """
    {
      "models": [
        { "name": "models/gemini-4.0-flash", "displayName": "Gemini 4.0 Flash", "version": "4.0", "inputTokenLimit": 2097152, "supportedGenerationMethods": ["generateContent"] }
      ]
    }
    """;

    private static (GeminiCatalogService Servico, StubHandler Handler, IMemoryCache Cache) CriarServico(
        string json,
        string? chave = "chave-teste",
        HttpStatusCode estado = HttpStatusCode.OK,
        IReadOnlyCollection<string>? indisponiveis = null,
        IReadOnlyDictionary<string, HttpStatusCode>? respostasEspecificas = null,
        string[]? jsonsPorChamada = null,
        IReadOnlyCollection<string>? comAtraso = null,
        TimeSpan? timeout = null)
    {
        var settings = new Mock<ISettingsRepository>();
        settings.Setup(s => s.GetValueAsync("ApiKeys:Gemini")).ReturnsAsync(chave);

        var handler = new StubHandler(json, estado, indisponiveis, respostasEspecificas, jsonsPorChamada, comAtraso);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var http = new HttpClient(handler);
        if (timeout is not null)
            http.Timeout = timeout.Value;

        var servico = new GeminiCatalogService(http, settings.Object, cache, NullLogger<GeminiCatalogService>.Instance);

        return (servico, handler, cache);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private const string PrefixoVerificacao = ":generateContent";

        private readonly string[] _jsons;
        private readonly HttpStatusCode _estado;
        private readonly IReadOnlyCollection<string> _indisponiveis;
        private readonly IReadOnlyDictionary<string, HttpStatusCode> _respostasEspecificas;
        private readonly IReadOnlyCollection<string> _comAtraso;

        public StubHandler(
            string json,
            HttpStatusCode estado = HttpStatusCode.OK,
            IReadOnlyCollection<string>? indisponiveis = null,
            IReadOnlyDictionary<string, HttpStatusCode>? respostasEspecificas = null,
            string[]? jsonsPorChamada = null,
            IReadOnlyCollection<string>? comAtraso = null)
        {
            _jsons = jsonsPorChamada is { Length: > 0 } ? jsonsPorChamada : new[] { json };
            _estado = estado;
            _indisponiveis = indisponiveis ?? Array.Empty<string>();
            _respostasEspecificas = respostasEspecificas ?? new Dictionary<string, HttpStatusCode>();
            _comAtraso = comAtraso ?? Array.Empty<string>();
        }

        public int ChamadasDeCatalogo { get; private set; }

        public int ChamadasDeVerificacao { get; private set; }

        public HttpRequestMessage? UltimoPedido { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UltimoPedido = request;
            var url = request.RequestUri!.ToString();

            if (!url.Contains(PrefixoVerificacao, StringComparison.OrdinalIgnoreCase))
            {
                var json = _jsons[Math.Min(ChamadasDeCatalogo, _jsons.Length - 1)];
                ChamadasDeCatalogo++;
                return Resposta(_estado, json);
            }

            ChamadasDeVerificacao++;
            var id = ExtrairId(url);

            // Simula um modelo que não responde dentro do tempo (o HttpClient cancela pelo seu Timeout).
            if (_comAtraso.Contains(id, StringComparer.OrdinalIgnoreCase))
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);

            if (_indisponiveis.Contains(id, StringComparer.OrdinalIgnoreCase))
                return Resposta(HttpStatusCode.NotFound, "{\"error\":{\"status\":\"NOT_FOUND\"}}");

            if (_respostasEspecificas.TryGetValue(id, out var especifica))
                return Resposta(especifica, "{}");

            return Resposta(HttpStatusCode.OK, "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"p\"}]}}]}");
        }

        private static string ExtrairId(string url)
        {
            var inicio = url.IndexOf("/models/", StringComparison.OrdinalIgnoreCase) + "/models/".Length;
            var fim = url.IndexOf(PrefixoVerificacao, inicio, StringComparison.OrdinalIgnoreCase);
            return fim > inicio ? url[inicio..fim] : string.Empty;
        }

        private static HttpResponseMessage Resposta(HttpStatusCode estado, string json)
            => new(estado) { Content = new StringContent(json) };
    }
}

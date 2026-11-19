using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Interfaces.Services;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LLMLocalCloudArena.Services.Implementations.Services;

public class OpenRouterCatalogService : IOpenRouterCatalogService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenRouterCatalogService> _logger;
    private const string ModelsUrl = "https://openrouter.ai/api/v1/models";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Allowlist explícita dos modelos :free aprovados para chat genérico.
    /// Modelos não incluídos aqui são rejeitados — mesmo que a API do OpenRouter os liste.
    /// Motivo: restrições de acesso (agentic harnesses), data training obrigatório,
    /// classificadores de segurança, geração de música, routers, ou expiração iminente.
    /// Actualizar manualmente quando novos modelos são validados.
    /// </summary>
    private static readonly HashSet<string> ApprovedFreeChatModels = new(StringComparer.OrdinalIgnoreCase)
    {
        "google/gemma-4-31b-it:free",
        "google/gemma-4-26b-a4b-it:free",
        "nvidia/nemotron-3-ultra-550b-a55b:free",
        "nvidia/nemotron-3-super-120b-a12b:free",
        "nvidia/nemotron-3.5-lightning:free",
        "nvidia/nemotron-3-nano-omni-30b-a3b-reasoning:free",
        "minimax/minimax-m3:free",
        "minimax/minimax-m2.7:free",
        "z-ai/glm-5.2:free"
    };

    public OpenRouterCatalogService(HttpClient httpClient, ILogger<OpenRouterCatalogService> logger) { _httpClient = httpClient; _logger = logger; }

    public async Task<List<OpenRouterCatalogModel>> GetFreeModelsAsync(CancellationToken cancellationToken = default)
    {
        var modelos = await ObterCatalogoAsync(cancellationToken);

        return modelos
            .Where(m => m.EhRouter && EhModeloChatValido(m.Id))
            .OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<List<OpenRouterCatalogModel>> GetAllModelsAsync(CancellationToken cancellationToken = default)
        => await ObterCatalogoAsync(cancellationToken);

    private async Task<List<OpenRouterCatalogModel>> ObterCatalogoAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync(ModelsUrl, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var catalogo = await JsonSerializer.DeserializeAsync<CatalogResponse>(stream, JsonOptions, cancellationToken);
            return (catalogo?.Data ?? new())
                .Select(m => new OpenRouterCatalogModel
                {
                    Id = m.Id ?? string.Empty,
                    Nome = m.Name ?? string.Empty,
                    ContextLength = (int?)m.ContextLength,
                    EhRouter = ParsePrice(m.Pricing?.Prompt) == 0 && ParsePrice(m.Pricing?.Completion) == 0,
                    Descricao = m.Description ?? string.Empty,
                    ReleaseDate = m.Created.HasValue ? DateTimeOffset.FromUnixTimeSeconds(m.Created.Value).UtcDateTime : (DateTime?)null,
                    IntelligenceIndex = m.Benchmarks?.ArtificialAnalysis?.IntelligenceIndex,
                    CodingIndex = m.Benchmarks?.ArtificialAnalysis?.CodingIndex,
                    AgenticIndex = m.Benchmarks?.ArtificialAnalysis?.AgenticIndex
                })
                .Where(m => !string.IsNullOrWhiteSpace(m.Id))
                .OrderBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { _logger.LogWarning(ex, "Não foi possível obter catálogo OpenRouter."); throw; }
    }

    internal static bool EhModeloChatValido(string? modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId)) return false;
        return ApprovedFreeChatModels.Contains(modelId);
    }

    private static decimal ParsePrice(string? valor) => decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out var preco) ? preco : 0;

    private sealed class CatalogResponse { public List<CatalogEntry> Data { get; set; } = new(); }
    private sealed class CatalogEntry
    {
        public string? Id { get; set; }
        public string? Name { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("context_length")]
        public long? ContextLength { get; set; }
        public CatalogPricing? Pricing { get; set; }
        public long? Created { get; set; }
        public CatalogBenchmarks? Benchmarks { get; set; }
    }
    private sealed class CatalogPricing { public string? Prompt { get; set; } public string? Completion { get; set; } }

    private sealed class CatalogBenchmarks
    {
        [JsonPropertyName("artificial_analysis")]
        public ArtificialAnalysisBenchmarks? ArtificialAnalysis { get; set; }
    }

    private sealed class ArtificialAnalysisBenchmarks
    {
        [JsonPropertyName("intelligence_index")]
        public double? IntelligenceIndex { get; set; }

        [JsonPropertyName("coding_index")]
        public double? CodingIndex { get; set; }

        [JsonPropertyName("agentic_index")]
        public double? AgenticIndex { get; set; }
    }
}

using LLMLocalCloudArena.Models.DTO;
using System.Globalization;

namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Resolve o ano de treino injetado no prompt de auditoria. A origem deixa de ser
/// exclusivamente o catálogo OpenRouter: usa o modelo realmente servido, o catálogo
/// Gemini quando aplicável e, por último, uma heurística conservadora por família.
/// </summary>
public static class TrainingYearResolver
{
    public const string DefaultYear = "2024";

    public static string Resolve(
        string? modelName,
        string? resolvedModel,
        IEnumerable<OpenRouterCatalogModel>? openRouterModels,
        IEnumerable<GeminiCatalogModel>? geminiModels)
    {
        string? key = !string.IsNullOrWhiteSpace(resolvedModel) ? resolvedModel.Trim() : modelName?.Trim();
        if (string.IsNullOrWhiteSpace(key))
            return DefaultYear;

        var openRouter = openRouterModels?.FirstOrDefault(m =>
            Matches(m.Id, key) || Matches(m.Nome, key));
        if (openRouter != null)
            return openRouter.TrainingYear;

        var gemini = geminiModels?.FirstOrDefault(m =>
            Matches(m.Id, key) || Matches(key, m.Id));
        if (gemini != null)
            return ResolveGemini(gemini);

        return ResolveHeuristic(key);
    }

    /// <summary>
    /// Heurística por família de modelos. Devolve <see cref="DefaultYear"/> (2024)
    /// quando não reconhece o modelo — mantém o comportamento conservador anterior.
    /// </summary>
    public static string ResolveHeuristic(string? model)
    {
        if (string.IsNullOrWhiteSpace(model))
            return DefaultYear;

        string lower = model.ToLowerInvariant();

        if (lower.Contains("openrouter/free"))
            return DefaultYear;

        if (lower.Contains("gemini-3"))
            return "2025";
        if (lower.Contains("gemini-2.5"))
            return "2025";
        if (lower.Contains("gemini-2"))
            return "2024";
        if (lower.Contains("gemini-1"))
            return "2023";

        if (lower.Contains("gemma-4"))
            return "2025";
        if (lower.Contains("gemma-3"))
            return "2024";

        return DefaultYear;
    }

    private static string ResolveGemini(GeminiCatalogModel model)
    {
        string heuristica = ResolveHeuristic(model.Id);
        if (!string.Equals(heuristica, DefaultYear, StringComparison.Ordinal))
            return heuristica;

        if (model.ReleaseDate.HasValue && model.ReleaseDate.Value.Year >= 2023)
            return model.ReleaseDate.Value.Year.ToString(CultureInfo.InvariantCulture);

        return DefaultYear;
    }

    private static bool Matches(string? candidate, string key)
    {
        if (string.IsNullOrWhiteSpace(candidate) || string.IsNullOrWhiteSpace(key))
            return false;

        return candidate.Equals(key, StringComparison.OrdinalIgnoreCase)
            || candidate.Contains(key, StringComparison.OrdinalIgnoreCase)
            || key.Contains(candidate, StringComparison.OrdinalIgnoreCase);
    }
}

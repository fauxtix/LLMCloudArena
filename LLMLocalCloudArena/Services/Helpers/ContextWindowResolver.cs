namespace LLMLocalCloudArena.Services.Helpers;

public static class ContextWindowResolver
{
    public const int OpenRouterDefaultContextLength = 32_768;
    public const int GeminiDefaultContextLength = 1_048_576;

    /// <summary>
    /// Fallback para modelos Gemini quando o catálogo da API não está disponível.
    /// A fonte primária é o catálogo dinâmico (ver <c>GeminiCatalogService</c>).
    /// </summary>
    private static readonly Dictionary<string, int> GeminiContextLengths = new(StringComparer.OrdinalIgnoreCase)
    {
        { "gemini-3.8-flash", 1_048_576 },
        { "gemini-3.5-flash", 1_048_576 },
        { "gemini-3.5-flash-lite", 1_048_576 }
    };

    public static int GetContextLength(
        string provider,
        string model,
        IReadOnlyDictionary<string, int>? catalogContextLengths = null)
    {
        return TryGetKnownContextLength(provider, model, catalogContextLengths, out var length)
            ? length
            : OpenRouterDefaultContextLength;
    }

    public static bool TryGetKnownContextLength(
        string provider,
        string model,
        IReadOnlyDictionary<string, int>? catalogContextLengths,
        out int contextLength)
    {
        if (string.Equals(provider, "Gemini", StringComparison.OrdinalIgnoreCase))
        {
            // Preferir o catálogo da API (modelos atuais, incluindo novos/renomeados).
            if (!string.IsNullOrWhiteSpace(model) &&
                catalogContextLengths is not null &&
                catalogContextLengths.TryGetValue(model, out var apiLength) &&
                apiLength > 0)
            {
                contextLength = apiLength;
                return true;
            }

            // Fallback: modelos conhecidos e valor por omissão quando a API não está disponível.
            contextLength = !string.IsNullOrWhiteSpace(model) &&
                            GeminiContextLengths.TryGetValue(model, out var geminiLength)
                ? geminiLength
                : GeminiDefaultContextLength;
            return true;
        }

        if (!string.IsNullOrWhiteSpace(model) &&
            catalogContextLengths is not null &&
            catalogContextLengths.TryGetValue(model, out var catalogLength))
        {
            contextLength = catalogLength;
            return true;
        }

        contextLength = OpenRouterDefaultContextLength;
        return false;
    }
}
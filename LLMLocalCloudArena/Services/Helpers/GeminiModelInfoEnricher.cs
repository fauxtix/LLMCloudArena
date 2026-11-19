using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Preenche, nos modelos do catálogo Gemini, os dados que a API da Google não fornece
/// (descrição, data de lançamento e índices de Inteligência/Codificação/Agente do
/// Artificial Analysis), cruzando com o catálogo do <b>OpenRouter</b>.
/// </summary>
/// <remarks>
/// A correspondência é determinística: o modelo Gemini <c>gemini-3.8-flash</c> corresponde ao
/// modelo <c>google/gemini-3.8-flash</c> do OpenRouter. Não há "fuzzy matching" — se não existir
/// correspondência exata, os campos extra ficam a nulo/vazio.
/// Devolve <b>cópias</b> dos modelos: não altera os objetos recebidos (podem vir de uma cache
/// partilhada).
/// </remarks>
public static class GeminiModelInfoEnricher
{
    private const string PrefixoOpenRouterGoogle = "google/";

    /// <summary>
    /// Devolve uma nova lista de modelos Gemini com os dados extra copiados do
    /// <paramref name="catalogoOpenRouter"/> quando existe correspondência.
    /// </summary>
    public static IReadOnlyList<GeminiCatalogModel> Enriquecer(
        IEnumerable<GeminiCatalogModel> modelosGemini,
        IEnumerable<OpenRouterCatalogModel> catalogoOpenRouter)
    {
        var porId = new Dictionary<string, OpenRouterCatalogModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var modelo in catalogoOpenRouter)
            porId.TryAdd(modelo.Id, modelo);

        var resultado = new List<GeminiCatalogModel>();

        foreach (var origem in modelosGemini)
        {
            porId.TryGetValue(PrefixoOpenRouterGoogle + origem.Id, out var correspondencia);

            resultado.Add(new GeminiCatalogModel
            {
                Id = origem.Id,
                DisplayName = origem.DisplayName,
                Version = origem.Version,
                ContextLength = origem.ContextLength,
                SuportaGenerateContent = origem.SuportaGenerateContent,
                Descricao = correspondencia?.Descricao ?? origem.Descricao,
                ReleaseDate = correspondencia?.ReleaseDate ?? origem.ReleaseDate,
                IntelligenceIndex = correspondencia?.IntelligenceIndex ?? origem.IntelligenceIndex,
                CodingIndex = correspondencia?.CodingIndex ?? origem.CodingIndex,
                AgenticIndex = correspondencia?.AgenticIndex ?? origem.AgenticIndex
            });
        }

        return resultado;
    }
}

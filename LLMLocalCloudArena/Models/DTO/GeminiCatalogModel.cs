namespace LLMLocalCloudArena.Models.DTO;

/// <summary>
/// Modelo do catálogo devolvido pelo endpoint <c>GET /v1beta/models</c> do Gemini.
/// </summary>
public class GeminiCatalogModel
{
    /// <summary>Identificador do modelo, já sem o prefixo <c>models/</c> (ex. <c>gemini-3.8-flash</c>).</summary>
    public string Id { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Version { get; set; } = string.Empty;

    /// <summary>Tamanho da janela de contexto (campo <c>inputTokenLimit</c> da API).</summary>
    public int ContextLength { get; set; }

    /// <summary>Verdadeiro quando o modelo suporta <c>generateContent</c> (exclui embeddings, contagem de tokens, etc.).</summary>
    public bool SuportaGenerateContent { get; set; }

    // --- Campos abaixo NÃO vêm da API da Google. São preenchidos por cross-reference com o catálogo
    // do OpenRouter (fonte: Artificial Analysis), que expõe estes dados para os modelos Gemini.
    // Ficam a nulo/vazio quando não existe correspondência (ver Services/Helpers/GeminiModelInfoEnricher).

    /// <summary>Descrição do modelo (nula/vazia se desconhecida).</summary>
    public string Descricao { get; set; } = string.Empty;

    /// <summary>Data de lançamento (aprox.) do modelo; nula se desconhecida.</summary>
    public DateTime? ReleaseDate { get; set; }

    /// <summary>Índice de inteligência (Artificial Analysis); nulo se desconhecido.</summary>
    public double? IntelligenceIndex { get; set; }

    /// <summary>Índice de codificação (Artificial Analysis); nulo se desconhecido.</summary>
    public double? CodingIndex { get; set; }

    /// <summary>Índice agêntico (Artificial Analysis); nulo se desconhecido.</summary>
    public double? AgenticIndex { get; set; }
}

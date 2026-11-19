using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface IGeminiCatalogService
{
    /// <summary>
    /// Janela de contexto (<c>inputTokenLimit</c>) por modelo, para todos os modelos de geração de conteúdo.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> GetContextLengthsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Modelos Gemini que a app usa para chat (os mesmos candidatos Flash versionados de
    /// <see cref="GetChatCandidateModelsAsync"/>, máx. 5), com os dados do catálogo. Sem sondagens reais:
    /// é a listagem que a página "Modelos Cloud" mostra.
    /// </summary>
    Task<IReadOnlyList<GeminiCatalogModel>> GetChatModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Modelos Flash candidatos do catálogo, por ordem de preferência (mais recente primeiro) e **sem**
    /// sondagens reais. Serve para mostrar a lista depressa; a confirmação faz-se em
    /// <see cref="RefreshChatFallbackModelsAsync"/>. Máx. 5.
    /// </summary>
    Task<IReadOnlyList<string>> GetChatCandidateModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Modelos Flash de chat por ordem de preferência (mais recente primeiro), para o ciclo de fallback.
    /// Apenas modelos que responderam a uma verificação real; máx. 5.
    /// </summary>
    Task<IReadOnlyList<string>> GetChatFallbackModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Ignora o que está em cache e volta a consultar/verificar a lista de modelos de chat.
    /// Usado pelo botão "Atualizar lista" e pela atualização automática quando um modelo deixa de existir.
    /// </summary>
    Task<IReadOnlyList<string>> RefreshChatFallbackModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Confirma com uma chamada real se um modelo específico responde (usado para mostrar o estado
    /// do modelo gravado quando não faz parte da lista de modelos Flash verificados).
    /// </summary>
    Task<bool> ModeloRespondeAsync(string modelId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Não há chave da API Gemini configurada. Tipo próprio para a UI conseguir distinguir
/// "falta a chave" de "falha de ligação / tempo excedido".
/// </summary>
public sealed class ChaveApiGeminiEmFaltaException : InvalidOperationException
{
    public ChaveApiGeminiEmFaltaException(string message) : base(message) { }
}

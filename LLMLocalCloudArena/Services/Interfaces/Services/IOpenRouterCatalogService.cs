using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface IOpenRouterCatalogService
{
    Task<List<OpenRouterCatalogModel>> GetFreeModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Catálogo completo do OpenRouter, incluindo modelos pagos. Serve apenas para <b>enriquecer</b>
    /// informação de outros providers (ex.: os Gemini da Google). Não usar para escolher modelos de
    /// chat (para isso existe <see cref="GetFreeModelsAsync"/> com a allowlist).
    /// </summary>
    Task<List<OpenRouterCatalogModel>> GetAllModelsAsync(CancellationToken cancellationToken = default);
}

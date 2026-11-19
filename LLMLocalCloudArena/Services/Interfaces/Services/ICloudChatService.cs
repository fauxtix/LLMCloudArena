namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface ICloudChatService
{
    string ProviderName { get; }
    IAsyncEnumerable<LLMLocalCloudArena.Models.DTO.CloudChatChunk> StreamChatAsync(
        LLMLocalCloudArena.Models.DTO.CloudChatPayload payload,
        CancellationToken ct = default);
}
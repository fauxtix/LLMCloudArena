using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;

namespace LLMLocalCloudArena.Services.Interfaces.Repositories;

public interface IConversationRepository
{
    Task<int> CreateConversationAsync(string titulo, string nomeModelo, string? descricao = null);
    Task<bool> UpdateDescricaoAsync(int conversationId, string descricao);
    Task<bool> AddMessageAsync(ChatConversationMessage message);
    Task<bool> TouchConversationAsync(int conversationId);
    Task<List<ChatConversation>> GetConversationsAsync();
    Task<List<ChatConversationMessage>> GetMessagesAsync(int conversationId);
    Task<HashSet<int>> GetConversationIdsLinkedToBenchmarksAsync(IEnumerable<int> conversationIds);
    Task<bool> DeleteConversationAsync(int conversationId);
    Task<bool> DeleteConversationsExceptAsync(IEnumerable<int> conversationIdsToPreserve);
    Task<List<ConversationExportItem>> GetAllForExportAsync();
    Task<(int Conversas, int Mensagens)> ImportAsync(List<ConversationExportItem> itens);
}

using LLMLocalCloudArena.Models.Entities;

namespace LLMLocalCloudArena.Models.DTO;

public class ConversationExportItem
{
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string NomeModelo { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public DateTime DataUltimaAtividade { get; set; }
    public List<ChatConversationMessage> Mensagens { get; set; } = new();
}

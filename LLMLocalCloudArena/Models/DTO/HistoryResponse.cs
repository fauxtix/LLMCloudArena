namespace LLMLocalCloudArena.Models.DTO;

public class HistoryResponse
{
    public int Id { get; set; }
    public string TextoPrompt { get; set; } = string.Empty;
    public string TextoResposta { get; set; } = string.Empty;
    public string NomeModelo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public DateTime DataCriacao { get; set; }
    public float? Slot1Rating { get; set; }
    public float? Slot2Rating { get; set; }
}

namespace LLMLocalCloudArena.Models.DTO;

/// <summary>
/// Comparação emparelhada entre os dois modelos com mais respostas avaliadas.
/// Cada prompt conta uma vez; o vencedor é decidido pela média dos slots com nota.
/// </summary>
public sealed class HeadToHeadResult
{
    public string ModelA { get; set; } = string.Empty;
    public string ModelB { get; set; } = string.Empty;
    public int ComparablePrompts { get; set; }
    public int WinsA { get; set; }
    public int WinsB { get; set; }
    public int Ties { get; set; }
    public double? AverageDelta { get; set; }
}

namespace LLMLocalCloudArena.Models.DTO;

public sealed class DashboardStats
{
    public int TotalPrompts { get; set; }
    public DateTime? UltimaAtividade { get; set; }
    public int TotalRespostas { get; set; }
    public int RespostasAvaliadas { get; set; }

    public double? CoberturaPercentual => TotalRespostas > 0
        ? Math.Round(RespostasAvaliadas * 100.0 / TotalRespostas, 0)
        : null;
}

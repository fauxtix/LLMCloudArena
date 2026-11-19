namespace LLMLocalCloudArena.Models.DTO;

public sealed class ModelRanking
{
    public string Model { get; set; } = string.Empty;
    public double Score { get; set; }
    public double Slot1Score { get; set; }
    public double Slot2Score { get; set; }
    public int TotalResponses { get; set; }
    public int JudgedResponses { get; set; }
    public double? JudgeDivergence { get; set; }

    // M�tricas de desempenho agregadas (m�dias por modelo)
    public double TokensPerSecond { get; set; }
    public double AvgResponseTimeMs { get; set; }
    public double AvgResponseTokens { get; set; }
}

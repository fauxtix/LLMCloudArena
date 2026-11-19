namespace LLMLocalCloudArena.Models.DTO;

public sealed class ModelChartData
{
    public string Model { get; set; } = string.Empty;
    public double Score { get; set; }
    public int TotalResponses { get; set; }
    public int Slot1Count { get; set; }
    public int Slot2Count { get; set; }
    public List<double> Slot1Metrics { get; set; } = new();
    public List<double> Slot2Metrics { get; set; } = new();
}

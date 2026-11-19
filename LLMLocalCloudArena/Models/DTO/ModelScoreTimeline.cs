namespace LLMLocalCloudArena.Models.DTO;

public sealed class ModelScoreTimeline
{
    public string Model { get; set; } = string.Empty;
    public List<TimelinePoint> Points { get; set; } = new();
}

public sealed class TimelinePoint
{
    public DateTime Data { get; set; }
    public double ScoreAcumulado { get; set; }
}

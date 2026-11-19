using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Models.DTO;

/// <summary>
/// Resumo de um tópico na página Benchmarks: melhor modelo, score médio e
/// recomendação (limiar de excelência da app: >= 4,0/5).
/// </summary>
public class TopicInsight
{
    public PromptTopic Topic { get; set; }
    public string BestModel { get; set; } = string.Empty;
    public double BestScore { get; set; }
    public int EvaluatedCount { get; set; }
    public bool Recommended { get; set; }
}

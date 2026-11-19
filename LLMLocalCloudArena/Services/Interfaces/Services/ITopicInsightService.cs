using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface ITopicInsightService
{
    /// <summary>
    /// Agrupa as avaliações por tópico e devolve o melhor modelo (score médio),
    /// a contagem de avaliações e a recomendação por tópico.
    /// </summary>
    List<TopicInsight> Build(IEnumerable<BenchmarkEvaluationModel> benchmarks);
}

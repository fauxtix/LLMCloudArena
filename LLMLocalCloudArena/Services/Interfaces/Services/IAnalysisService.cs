using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Interfaces.Services;

public interface IAnalysisService
{
    Task<BenchmarkAnalysisResult> AnalisarBenchmarksAsync(
            List<BenchmarkEvaluationModel> benchmarks,
            CancellationToken cancellationToken = default);
}

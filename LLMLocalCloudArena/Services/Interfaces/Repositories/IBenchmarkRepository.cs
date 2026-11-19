using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;

namespace LLMLocalCloudArena.Services.Interfaces.Repositories;

public interface IBenchmarkRepository
{
    Task<bool> DeletePromptAndHistoryAsync(int promptId);
    Task<bool> DeleteSpecificResponseAsync(int responseId);
    Task<int> DeleteResponsesAsync(IEnumerable<int> responseIds);
    Task<bool> UpdatePromptAsync(int id, string newText);
    Task<bool> UpdateResponseTextAsync(int responseId, string newText);
    Task<int> CreatePromptAsync(string textoPrompt, double temperatura, string descricao);
    Task<(int PromptId, string Descricao)> GetOrCreatePromptIdAsync(string textoPrompt, string descricao, double temperatura);
    Task<string?> FindDescriptionByTextAsync(string textoPrompt);
    Task CreateResponseAsync(BenchmarkResponse response);
    Task<BenchmarkPrompt?> GetBenchmarkByIdAsync(int promptId);
    Task<List<BenchmarkPrompt>> GetAllBenchmarksAsync();
    Task<bool> UpdateResponseEvaluationAsync(BenchmarkResponse res);
    Task<IEnumerable<BenchmarkEvaluationModel>> BenchmarkResponseEvaluationAsync();
    Task<string?> GetBestModelAsync();
    Task<List<ModelRanking>> GetModelRankingAsync();
    Task<HeadToHeadResult> GetHeadToHeadAsync();
    Task<List<ModelChartData>> GetModelChartDataAsync();
    Task<DashboardStats> GetDashboardStatsAsync();
    Task<List<ModelScoreTimeline>> GetScoreTimelineAsync();
    Task<bool> DeleteAllPromptsAndHistoryAsync();
    Task<IEnumerable<HistoryResponse>> HistoryResponseAsync();
    Task<PromptFeedback> GetBenchmarkJudgesFeedbackByIdAsync(int promptId);
    Task<BenchmarkResponse> GetBenchmarkAnswersByIdAsync(int promptId);
}

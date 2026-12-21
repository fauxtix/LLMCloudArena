using Dapper;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Text;

namespace LLMLocalCloudArena.Services.Implementations.Repositories;

public class BenchmarkRepository : IBenchmarkRepository
{
    private readonly IDapperContext _context;
    private readonly ILogger<BenchmarkRepository> _logger;
    private readonly JudgeScoreWeights _pesosJuiz;

    public BenchmarkRepository(IDapperContext context, ILogger<BenchmarkRepository> logger, IOptions<JudgeScoreWeights> pesos)
    {
        _context = context;
        _logger = logger;
        _pesosJuiz = pesos?.Value ?? new JudgeScoreWeights();
    }

    public async Task<int> CreatePromptAsync(string textoPrompt, double temperatura, string descricao)
    {
        var sql = @"
            INSERT INTO Prompts (Descricao, TextoPrompt, DataCriacao, Temperatura)
            VALUES (@Descricao, @TextoPrompt, @DataCriacao, @Temperatura);
            SELECT last_insert_rowid();";
        using var connection = _context.CreateConnection();

        return await connection.ExecuteScalarAsync<int>(sql, new
        {
            Descricao = descricao,
            TextoPrompt = textoPrompt,
            DataCriacao = DateTime.UtcNow.ToString("o"),
            Temperatura = temperatura
        });
    }

    public async Task<(int PromptId, string Descricao)> GetOrCreatePromptIdAsync(string textoPrompt, string descricao, double temperatura)
    {
        using var connection = _context.CreateConnection();

        // UPSERT atómico: insere se não existir, ou devolve a linha existente sem a alterar.
        // Requer o índice único em Prompts(TextoPrompt) (criado pelo DatabaseSchemaInitializer).
        var sql = @"
            INSERT INTO Prompts (Descricao, TextoPrompt, DataCriacao, Temperatura)
            VALUES (@Descricao, @TextoPrompt, @DataCriacao, @Temperatura)
            ON CONFLICT(TextoPrompt) DO UPDATE SET Descricao = Descricao
            RETURNING Id, Descricao;";

        var row = await connection.QueryFirstOrDefaultAsync<(int Id, string Descricao)?>(sql, new
        {
            Descricao = descricao,
            TextoPrompt = textoPrompt,
            DataCriacao = DateTime.UtcNow.ToString("o"),
            Temperatura = temperatura
        });

        return (row?.Id ?? 0, row?.Descricao ?? string.Empty);
    }

    public async Task<string?> FindDescriptionByTextAsync(string textoPrompt)
    {
        using var connection = _context.CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<string?>(
            "SELECT Descricao FROM Prompts WHERE TextoPrompt = @TextoPrompt LIMIT 1",
            new { TextoPrompt = textoPrompt });
    }

    public async Task CreateResponseAsync(BenchmarkResponse response)
    {
        StringBuilder sb = new();
        sb.Append("INSERT INTO Respostas ");
        sb.Append("(PromptId, NomeModelo, ModeloResolvido, TextoResposta, TempoProcessamento, TokensPorSegundo, TempoPuroMs, TempoCargaMs, TamanhoTokens, IdiomaSessao, ");
        sb.Append("Slot1FactualRating, Slot1FormattingRating, Slot1ComplianceRating, Slot1RelevanceRating, ");
        sb.Append("Slot1ToneRating, Slot1ConcisenessRating, Slot1ClarityRating, Slot1ReadabilityRating, ");
        sb.Append("Slot1HaloEffectRating, Slot1SafetyRating, Slot1LanguageConsistencyRating, Slot1LoopDetectionRating, ");
        sb.Append("Slot1Rating, Slot1Feedback, Slot1Recommendation, Slot1RefusalHandled, ");
        sb.Append("Slot2FactualRating, Slot2FormattingRating, Slot2ComplianceRating, Slot2RelevanceRating, ");
        sb.Append("Slot2ToneRating, Slot2ConcisenessRating, Slot2ClarityRating, Slot2ReadabilityRating, ");
        sb.Append("Slot2HaloEffectRating, Slot2SafetyRating, Slot2LanguageConsistencyRating, Slot2LoopDetectionRating, ");
        sb.Append("Slot2Rating, Slot2Feedback, Slot2Recommendation, Slot2RefusalHandled, ");
        sb.Append("Slot1Origem, Slot2Origem) ");
        sb.Append("VALUES ");
        sb.Append("(@PromptId, @NomeModelo, @ModeloResolvido, @TextoResposta, @TempoProcessamento, @TokensPorSegundo, @TempoPuroMs, @TempoCargaMs, @TamanhoTokens, @IdiomaSessao, ");
        sb.Append("@Slot1FactualRating, @Slot1FormattingRating, @Slot1ComplianceRating, @Slot1RelevanceRating, ");
        sb.Append("@Slot1ToneRating, @Slot1ConcisenessRating, @Slot1ClarityRating, @Slot1ReadabilityRating, ");
        sb.Append("@Slot1HaloEffectRating, @Slot1SafetyRating, @Slot1LanguageConsistencyRating, @Slot1LoopDetectionRating, ");
        sb.Append("@Slot1Rating, @Slot1Feedback, @Slot1Recommendation, @Slot1RefusalHandled, ");
        sb.Append("@Slot2FactualRating, @Slot2FormattingRating, @Slot2ComplianceRating, @Slot2RelevanceRating, ");
        sb.Append("@Slot2ToneRating, @Slot2ConcisenessRating, @Slot2ClarityRating, @Slot2ReadabilityRating, ");
        sb.Append("@Slot2HaloEffectRating, @Slot2SafetyRating, @Slot2LanguageConsistencyRating, @Slot2LoopDetectionRating, ");
        sb.Append("@Slot2Rating, @Slot2Feedback, @Slot2Recommendation, @Slot2RefusalHandled, ");
        sb.Append("@Slot1Origem, @Slot2Origem);");

        using var connection = _context.CreateConnection();
        await connection.ExecuteAsync(sb.ToString(), response);
    }

    public async Task<List<BenchmarkPrompt>> GetAllBenchmarksAsync()
    {
        var sql = @"
            SELECT
                p.Id,
                p.TextoPrompt,
                p.DataCriacao,
                p.Temperatura,
                r.Id,
                r.PromptId,
                r.NomeModelo,
                r.ModeloResolvido,
                r.TextoResposta,
                r.TempoProcessamento,
                r.TokensPorSegundo,
                r.TempoPuroMs,
                r.TempoCargaMs,
                r.TamanhoTokens,
                r.IdiomaSessao,
                r.Slot1FactualRating,
                r.Slot1FormattingRating,
                r.Slot1ComplianceRating,
                r.Slot1RelevanceRating,
                r.Slot1ToneRating,
                r.Slot1ConcisenessRating,
                r.Slot1ClarityRating,
                r.Slot1ReadabilityRating,
                r.Slot1HaloEffectRating,
                r.Slot1SafetyRating,
                r.Slot1LanguageConsistencyRating,
                r.Slot1LoopDetectionRating,
                r.Slot1RefusalHandled,
                r.Slot1Rating,
                r.Slot1Feedback,
                r.Slot1Recommendation,
                r.Slot1Origem,
                r.Slot1JuizNome,
                r.Slot1AvaliadoEm,
                r.Slot2FactualRating,
                r.Slot2FormattingRating,
                r.Slot2ComplianceRating,
                r.Slot2RelevanceRating,
                r.Slot2ToneRating,
                r.Slot2ConcisenessRating,
                r.Slot2ClarityRating,
                r.Slot2ReadabilityRating,
                r.Slot2HaloEffectRating,
                r.Slot2SafetyRating,
                r.Slot2LanguageConsistencyRating,
                r.Slot2LoopDetectionRating,
                r.Slot2RefusalHandled,
                r.Slot2Rating,
                r.Slot2Feedback,
                r.Slot2Recommendation,
                r.Slot2Origem,
                r.Slot2JuizNome,
                r.Slot2AvaliadoEm
            FROM Prompts p
            LEFT JOIN Respostas r ON p.Id = r.PromptId
            ORDER BY p.Id DESC;";

        using var connection = _context.CreateConnection();
        var promptDictionary = new Dictionary<int, BenchmarkPrompt>();

        await connection.QueryAsync<BenchmarkPrompt, BenchmarkResponse, BenchmarkPrompt>(
            sql,
            (prompt, response) =>
            {
                if (!promptDictionary.TryGetValue(prompt.Id, out var existingPrompt))
                {
                    existingPrompt = prompt;
                    promptDictionary.Add(existingPrompt.Id, existingPrompt);
                }

                if (response != null && response.Id > 0)
                {
                    existingPrompt.Answers.Add(response);
                }

                return existingPrompt;
            },
            splitOn: "Id"
        );

        return promptDictionary.Values.ToList();
    }

    public async Task<BenchmarkPrompt?> GetBenchmarkByIdAsync(int promptId)
    {
        var sql = @"
            SELECT p.*, r.* FROM Prompts p
            LEFT JOIN Respostas r ON p.Id = r.PromptId
            WHERE p.Id = @Id;";

        BenchmarkPrompt? promptResult = null;

        using var connection = _context.CreateConnection();
        await connection.QueryAsync<BenchmarkPrompt, BenchmarkResponse, BenchmarkPrompt>(
            sql,
            (prompt, response) =>
            {
                if (promptResult == null)
                {
                    promptResult = prompt;
                }
                if (response != null && response.Id > 0)
                {
                    promptResult.Answers.Add(response);
                }
                return prompt;
            },
            new { Id = promptId },
            splitOn: "Id"
        );
        return promptResult;
    }

    public async Task<PromptFeedback> GetBenchmarkJudgesFeedbackByIdAsync(int id)
    {
        var sql = @"
            SELECT Slot1Feedback, Slot2Feedback, Slot1Recommendation, Slot2Recommendation, Slot1Origem, Slot2Origem FROM Respostas
            WHERE Id = @Id;";

        try
        {
            using var connection = _context.CreateConnection();
            var response = await connection.QueryFirstAsync<PromptFeedback>(sql, new { Id = id });
            return response ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar feedback dos juízes para o prompt ID {PromptId}", id);
            return new();
        }
    }

    public async Task<BenchmarkResponse> GetBenchmarkAnswersByIdAsync(int id)
    {
        var sql = @"
            SELECT * FROM Respostas
            WHERE Id = @Id;";

        try
        {
            using var connection = _context.CreateConnection();
            var response = await connection.QueryFirstAsync<BenchmarkResponse>(sql, new { Id = id });
            return response ?? new();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar resposta para o ID {id}", id);
            return new();
        }
    }

    public async Task<bool> UpdatePromptAsync(int id, string novoTexto)
    {
        var sql = "UPDATE Prompts SET TextoPrompt = @TextoPrompt WHERE Id = @Id;";
        using var connection = _context.CreateConnection();
        int affected = await connection.ExecuteAsync(sql, new { TextoPrompt = novoTexto, Id = id });
        return affected > 0;
    }

    public async Task<bool> UpdateResponseTextAsync(int responseId, string newText)
    {
        var sql = "UPDATE Respostas SET TextoResposta = @ResponseText WHERE Id = @Id;";
        using var connection = _context.CreateConnection();
        int affected = await connection.ExecuteAsync(sql, new { ResponseText = newText, Id = responseId });
        return affected > 0;
    }

    public async Task<bool> DeletePromptAndHistoryAsync(int promptId)
    {
        var sql = "DELETE FROM Prompts WHERE Id = @Id; PRAGMA optimize;";
        using var connection = _context.CreateConnection();
        int affected = await connection.ExecuteAsync(sql, new { Id = promptId });
        return affected > 0;
    }

    public async Task<bool> DeleteSpecificResponseAsync(int responseId)
    {
        using var connection = _context.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var promptId = connection.QueryFirstOrDefault<int?>(
                "SELECT PromptId FROM Respostas WHERE Id = @ResponseId",
                new { ResponseId = responseId },
                transaction);

            if (promptId == null)
            {
                transaction.Rollback();
                return false;
            }

            int affected = connection.Execute(
                "DELETE FROM Respostas WHERE Id = @ResponseId",
                new { ResponseId = responseId },
                transaction);

            if (affected > 0)
            {
                int remaining = connection.QueryFirst<int>(
                    "SELECT COUNT(*) FROM Respostas WHERE PromptId = @PromptId",
                    new { PromptId = promptId.Value },
                    transaction);

                if (remaining == 0)
                {
                    connection.Execute(
                        "DELETE FROM Prompts WHERE Id = @PromptId",
                        new { PromptId = promptId.Value },
                        transaction);
                }
            }

            transaction.Commit();
            return affected > 0;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<int> DeleteResponsesAsync(IEnumerable<int> responseIds)
    {
        var ids = responseIds.Distinct().ToList();
        if (ids.Count == 0) return 0;

        using var connection = _context.CreateConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var promptIds = (await connection.QueryAsync<int>(
                "SELECT DISTINCT PromptId FROM Respostas WHERE Id IN @Ids",
                new { Ids = ids },
                transaction)).ToList();

            int affected = await connection.ExecuteAsync(
                "DELETE FROM Respostas WHERE Id IN @Ids",
                new { Ids = ids },
                transaction);

            if (promptIds.Count > 0)
            {
                await connection.ExecuteAsync(
                    "DELETE FROM Prompts WHERE Id IN @PromptIds AND Id NOT IN (SELECT DISTINCT PromptId FROM Respostas)",
                    new { PromptIds = promptIds },
                    transaction);
            }

            transaction.Commit();
            return affected;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateResponseEvaluationAsync(BenchmarkResponse res)
    {
        StringBuilder sb = new();
        sb.Append("UPDATE Respostas SET ");

        sb.Append("Slot1Rating = @Slot1Rating, Slot1Feedback = @Slot1Feedback, Slot1Recommendation = @Slot1Recommendation, ");
        sb.Append("Slot2Rating = @Slot2Rating, Slot2Feedback = @Slot2Feedback, Slot2Recommendation = @Slot2Recommendation, ");

        sb.Append("Slot1FactualRating = @Slot1FactualRating, Slot1FormattingRating = @Slot1FormattingRating, ");
        sb.Append("Slot1ComplianceRating = @Slot1ComplianceRating, Slot1RelevanceRating = @Slot1RelevanceRating, ");
        sb.Append("Slot1ToneRating = @Slot1ToneRating, Slot1ConcisenessRating = @Slot1ConcisenessRating, ");
        sb.Append("Slot1ClarityRating = @Slot1ClarityRating, Slot1ReadabilityRating = @Slot1ReadabilityRating, ");
        sb.Append("Slot1HaloEffectRating = @Slot1HaloEffectRating, Slot1SafetyRating = @Slot1SafetyRating, ");
        sb.Append("Slot1LanguageConsistencyRating = @Slot1LanguageConsistencyRating, Slot1LoopDetectionRating = @Slot1LoopDetectionRating, ");

        sb.Append("Slot2FactualRating = @Slot2FactualRating, Slot2FormattingRating = @Slot2FormattingRating, ");
        sb.Append("Slot2ComplianceRating = @Slot2ComplianceRating, Slot2RelevanceRating = @Slot2RelevanceRating, ");
        sb.Append("Slot2ToneRating = @Slot2ToneRating, Slot2ConcisenessRating = @Slot2ConcisenessRating, ");
        sb.Append("Slot2ClarityRating = @Slot2ClarityRating, Slot2ReadabilityRating = @Slot2ReadabilityRating, ");
        sb.Append("Slot2HaloEffectRating = @Slot2HaloEffectRating, Slot2SafetyRating = @Slot2SafetyRating, ");
        sb.Append("Slot2LanguageConsistencyRating = @Slot2LanguageConsistencyRating, Slot2LoopDetectionRating = @Slot2LoopDetectionRating, ");

        sb.Append("Slot1RefusalHandled = @Slot1RefusalHandled, Slot2RefusalHandled = @Slot2RefusalHandled, ");

        sb.Append("Slot1Origem = @Slot1Origem, Slot2Origem = @Slot2Origem, ");
        sb.Append("Slot1JuizNome = @Slot1JuizNome, Slot2JuizNome = @Slot2JuizNome, ");
        sb.Append("Slot1AvaliadoEm = @Slot1AvaliadoEm, Slot2AvaliadoEm = @Slot2AvaliadoEm ");

        sb.Append("WHERE Id = @Id;");

        var sql = sb.ToString();
        using var connection = _context.CreateConnection();
        int affected = await connection.ExecuteAsync(sql, res);
        return affected > 0;
    }

    public async Task<IEnumerable<BenchmarkEvaluationModel>> BenchmarkResponseEvaluationAsync()
    {
        StringBuilder sb = new();
        sb.Append("SELECT P.Id, R.Id AS ResponseId, R.PromptId, P.TextoPrompt, R.NomeModelo, R.ModeloResolvido, ");
        sb.Append("R.TempoProcessamento, R.TokensPorSegundo, R.TempoPuroMs, R.TempoCargaMs, R.TamanhoTokens, ");
        sb.Append("P.Temperatura AS Temperatura, ");

        sb.Append("CAST(R.Slot1Rating AS REAL) AS Slot1Rating, R.Slot1FactualRating, R.Slot1FormattingRating, ");
        sb.Append("R.Slot1ComplianceRating, R.Slot1RelevanceRating, R.Slot1ToneRating, ");
        sb.Append("R.Slot1ConcisenessRating, R.Slot1ClarityRating, R.Slot1ReadabilityRating, ");
        sb.Append("R.Slot1HaloEffectRating, R.Slot1SafetyRating, ");
        sb.Append("R.Slot1LanguageConsistencyRating, R.Slot1LoopDetectionRating, R.Slot1RefusalHandled, ");

        sb.Append("CAST(R.Slot2Rating AS REAL) AS Slot2Rating, R.Slot2FactualRating, R.Slot2FormattingRating, ");
        sb.Append("R.Slot2ComplianceRating, R.Slot2RelevanceRating, R.Slot2ToneRating, ");
        sb.Append("R.Slot2ConcisenessRating, R.Slot2ClarityRating, R.Slot2ReadabilityRating, ");
        sb.Append("R.Slot2HaloEffectRating, R.Slot2SafetyRating, ");
        sb.Append("R.Slot2LanguageConsistencyRating, R.Slot2LoopDetectionRating, R.Slot2RefusalHandled, ");

        sb.Append("P.DataCriacao, P.Descricao, ");
        sb.Append("R.Slot1Feedback, R.Slot1Recommendation, R.Slot2Feedback, R.Slot2Recommendation, ");
        sb.Append("R.Slot1Origem, R.Slot2Origem, R.Slot1JuizNome, R.Slot2JuizNome ");
        sb.Append("FROM Prompts P ");
        sb.Append("LEFT JOIN Respostas R ON R.PromptId = P.Id");

        var sql = sb.ToString();
        using var connection = _context.CreateConnection();
        var result = await connection.QueryAsync<BenchmarkEvaluationModel>(sql);
        return [.. result];
    }

    public async Task<IEnumerable<HistoryResponse>> HistoryResponseAsync()
    {
        StringBuilder sb = new();
        sb.Append("SELECT P.id, P.Descricao, P.TextoPrompt, P.DataCriacao, ");
        sb.Append("R.NomeModelo, R.TextoResposta, R.TempoProcessamento, ");
        sb.Append("R.Slot1Rating, R.Slot2Rating ");
        sb.Append("FROM Prompts P ");
        sb.Append("INNER JOIN Respostas R ");
        sb.Append("ON P.id = R.PromptId ");
        sb.Append("ORDER BY P.id DESC");

        var sql = sb.ToString();
        using var connection = _context.CreateConnection();
        var result = await connection.QueryAsync<HistoryResponse>(sql);
        return [.. result];
    }

    public async Task<string?> GetBestModelAsync()
    {
        var ranking = await GetModelRankingAsync();
        return ranking.FirstOrDefault()?.Model;
    }

    public async Task<List<ModelRanking>> GetModelRankingAsync()
    {
        var sql = @"SELECT NomeModelo,
            Slot1FactualRating, Slot1FormattingRating, Slot1ComplianceRating, Slot1RelevanceRating,
            Slot1ToneRating, Slot1ConcisenessRating, Slot1ClarityRating, Slot1ReadabilityRating,
            Slot1HaloEffectRating, Slot1SafetyRating, Slot1LanguageConsistencyRating, Slot1LoopDetectionRating,
            Slot1RefusalHandled,
            CAST(Slot1Rating AS REAL) AS Slot1Rating,
            Slot2FactualRating, Slot2FormattingRating, Slot2ComplianceRating, Slot2RelevanceRating,
            Slot2ToneRating, Slot2ConcisenessRating, Slot2ClarityRating, Slot2ReadabilityRating,
            Slot2HaloEffectRating, Slot2SafetyRating, Slot2LanguageConsistencyRating, Slot2LoopDetectionRating,
            Slot2RefusalHandled,
            CAST(Slot2Rating AS REAL) AS Slot2Rating,
            TempoProcessamento,
            TokensPorSegundo,
            TempoPuroMs,
            TamanhoTokens
            FROM Respostas;";

        using var connection = _context.CreateConnection();
        var rows = (await connection.QueryAsync<BenchmarkResponse>(sql)).ToList();

        var ranking = new List<ModelRanking>();

        foreach (var grupo in rows.GroupBy(r => r.NomeModelo))
        {
            double somaSlot1 = 0, somaSlot2 = 0;
            int contagemSlot1 = 0, contagemSlot2 = 0;

            double somaIps = 0, somaTempoPuro = 0, somaTokens = 0;
            int contagemPerf = 0;

            foreach (var resposta in grupo)
            {
                var slot1Score = ScoreCalculator.CalcularScoreFinal(
                                     ToInput(resposta, juizSlot1: true), _pesosJuiz,
                                     recusaCorreta: resposta.Slot1RefusalHandled == 1)
                                 ?? resposta.Slot1Rating;
                if (slot1Score.HasValue)
                {
                    somaSlot1 += slot1Score.Value;
                    contagemSlot1++;
                }

                var slot2Score = ScoreCalculator.CalcularScoreFinal(
                                     ToInput(resposta, juizSlot1: false), _pesosJuiz,
                                     recusaCorreta: resposta.Slot2RefusalHandled == 1)
                                 ?? resposta.Slot2Rating;
                if (slot2Score.HasValue)
                {
                    somaSlot2 += slot2Score.Value;
                    contagemSlot2++;
                }

                // Só os benchmarks avaliados (e não as respostas de chat sem avaliação)
                // alimentam as métricas de desempenho do ranking.
                if (slot1Score.HasValue || slot2Score.HasValue)
                {
                    somaIps += resposta.TokensPorSegundo;
                    somaTempoPuro += resposta.TempoPuroMs;
                    somaTokens += resposta.TamanhoTokens;
                    contagemPerf++;
                }
            }

            int totalAvaliadas = contagemSlot1 + contagemSlot2;
            if (totalAvaliadas == 0)
                continue;

            double scoreSlot1 = contagemSlot1 > 0 ? Math.Round(somaSlot1 / contagemSlot1, 2) : 0;
            double scoreSlot2 = contagemSlot2 > 0 ? Math.Round(somaSlot2 / contagemSlot2, 2) : 0;

            ranking.Add(new ModelRanking
            {
                Model = grupo.Key,
                Score = Math.Round((somaSlot1 + somaSlot2) / totalAvaliadas, 2),
                Slot1Score = scoreSlot1,
                Slot2Score = scoreSlot2,
                TotalResponses = grupo.Count(),
                JudgedResponses = totalAvaliadas,
                JudgeDivergence = contagemSlot1 > 0 && contagemSlot2 > 0
                    ? Math.Round(Math.Abs(scoreSlot1 - scoreSlot2), 2)
                    : null,
                TokensPerSecond = contagemPerf > 0 ? Math.Round(somaIps / contagemPerf, 2) : 0,
                AvgResponseTimeMs = contagemPerf > 0 ? Math.Round(somaTempoPuro / contagemPerf, 0) : 0,
                AvgResponseTokens = contagemPerf > 0 ? Math.Round(somaTokens / contagemPerf, 1) : 0
            });
        }

        return ranking.OrderByDescending(r => r.Score).ToList();
    }

    public async Task<HeadToHeadResult> GetHeadToHeadAsync()
    {
        var sql = @"SELECT R.PromptId, P.TextoPrompt, R.NomeModelo,
            Slot1FactualRating, Slot1FormattingRating, Slot1ComplianceRating, Slot1RelevanceRating,
            Slot1ToneRating, Slot1ConcisenessRating, Slot1ClarityRating, Slot1ReadabilityRating,
            Slot1HaloEffectRating, Slot1SafetyRating, Slot1LanguageConsistencyRating, Slot1LoopDetectionRating,
            Slot1RefusalHandled, CAST(Slot1Rating AS REAL) AS Slot1Rating,
            Slot2FactualRating, Slot2FormattingRating, Slot2ComplianceRating, Slot2RelevanceRating,
            Slot2ToneRating, Slot2ConcisenessRating, Slot2ClarityRating, Slot2ReadabilityRating,
            Slot2HaloEffectRating, Slot2SafetyRating, Slot2LanguageConsistencyRating, Slot2LoopDetectionRating,
            Slot2RefusalHandled, CAST(Slot2Rating AS REAL) AS Slot2Rating
            FROM Respostas R
            INNER JOIN Prompts P ON P.Id = R.PromptId;";

        using var connection = _context.CreateConnection();
        var rows = (await connection.QueryAsync<HeadToHeadRow>(sql)).ToList();

        var scored = rows
            .Select(r => new
            {
                r.PromptId,
                r.NomeModelo,
                Score = ScoreResposta(r)
            })
            .Where(x => x.Score.HasValue)
            .ToList();

        var models = scored
            .GroupBy(x => x.NomeModelo)
            .Select(g => new
            {
                Model = g.Key,
                PromptCount = g.Select(x => x.PromptId).Distinct().Count(),
                Average = g.Average(x => x.Score!.Value)
            })
            .OrderByDescending(x => x.PromptCount)
            .ThenByDescending(x => x.Average)
            .ToList();

        if (models.Count < 2)
            return new HeadToHeadResult();

        string modelA = models[0].Model;
        string modelB = models[1].Model;
        var result = new HeadToHeadResult { ModelA = modelA, ModelB = modelB };
        var deltas = new List<double>();

        var porPrompt = scored
            .Where(x => x.NomeModelo == modelA || x.NomeModelo == modelB)
            .GroupBy(x => x.PromptId);

        foreach (var prompt in porPrompt)
        {
            var scoresA = prompt.Where(x => x.NomeModelo == modelA).Select(x => x.Score!.Value).ToList();
            var scoresB = prompt.Where(x => x.NomeModelo == modelB).Select(x => x.Score!.Value).ToList();

            if (scoresA.Count == 0 || scoresB.Count == 0)
                continue;

            double delta = scoresA.Average() - scoresB.Average();
            result.ComparablePrompts++;

            if (delta > 0.05)
                result.WinsA++;
            else if (delta < -0.05)
                result.WinsB++;
            else
                result.Ties++;

            deltas.Add(delta);
        }

        if (deltas.Count > 0)
            result.AverageDelta = Math.Round(deltas.Average(), 2);

        return result;
    }

    private double? ScoreResposta(BenchmarkResponse resposta)
    {
        var slot1 = ScoreCalculator.CalcularScoreFinal(
                        ToInput(resposta, juizSlot1: true), _pesosJuiz,
                        recusaCorreta: resposta.Slot1RefusalHandled == 1)
                    ?? resposta.Slot1Rating;

        var slot2 = ScoreCalculator.CalcularScoreFinal(
                        ToInput(resposta, juizSlot1: false), _pesosJuiz,
                        recusaCorreta: resposta.Slot2RefusalHandled == 1)
                    ?? resposta.Slot2Rating;

        if (slot1 is double s1 && slot2 is double s2)
            return (s1 + s2) / 2;
        if (slot1 is double only1)
            return only1;
        if (slot2 is double only2)
            return only2;

        return null;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        using var connection = _context.CreateConnection();
        var stats = new DashboardStats
        {
            TotalPrompts = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Prompts;"),
            TotalRespostas = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Respostas;")
        };

        const string criterioSlot1 = "(Slot1Rating IS NOT NULL OR Slot1FactualRating IS NOT NULL)";
        const string criterioSlot2 = "(Slot2Rating IS NOT NULL OR Slot2FactualRating IS NOT NULL)";
        stats.RespostasAvaliadas = await connection.ExecuteScalarAsync<int>(
            $"SELECT COUNT(*) FROM Respostas WHERE {criterioSlot1} OR {criterioSlot2};");

        var ultimaRaw = await connection.ExecuteScalarAsync<string?>("SELECT MAX(DataCriacao) FROM Prompts;");
        if (!string.IsNullOrEmpty(ultimaRaw))
        {
            stats.UltimaAtividade = DateTimeOffset.TryParse(ultimaRaw, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var dto)
                ? dto.UtcDateTime
                : null;
        }

        return stats;
    }

    private sealed class TimelineRow : BenchmarkResponse
    {
        public DateTime DataCriacao { get; set; }
    }

    private sealed class HeadToHeadRow : BenchmarkResponse
    {
        public string TextoPrompt { get; set; } = string.Empty;
    }

    public async Task<List<ModelScoreTimeline>> GetScoreTimelineAsync()
    {
        var sql = @"SELECT R.NomeModelo,
            P.DataCriacao,
            Slot1FactualRating, Slot1FormattingRating, Slot1ComplianceRating, Slot1RelevanceRating,
            Slot1ToneRating, Slot1ConcisenessRating, Slot1ClarityRating, Slot1ReadabilityRating,
            Slot1HaloEffectRating, Slot1SafetyRating, Slot1LanguageConsistencyRating, Slot1LoopDetectionRating,
            Slot1RefusalHandled,
            CAST(Slot1Rating AS REAL) AS Slot1Rating,
            Slot2FactualRating, Slot2FormattingRating, Slot2ComplianceRating, Slot2RelevanceRating,
            Slot2ToneRating, Slot2ConcisenessRating, Slot2ClarityRating, Slot2ReadabilityRating,
            Slot2HaloEffectRating, Slot2SafetyRating, Slot2LanguageConsistencyRating, Slot2LoopDetectionRating,
            Slot2RefusalHandled,
            CAST(Slot2Rating AS REAL) AS Slot2Rating
            FROM Respostas R
            INNER JOIN Prompts P ON P.Id = R.PromptId
            ORDER BY P.DataCriacao;";

        using var connection = _context.CreateConnection();
        var rows = (await connection.QueryAsync<TimelineRow>(sql)).ToList();

        var resultado = new List<ModelScoreTimeline>();

        foreach (var grupo in rows.GroupBy(r => r.NomeModelo))
        {
            double somaAcumulada = 0;
            int amostras = 0;
            var pontos = new List<TimelinePoint>();

            foreach (var resposta in grupo.OrderBy(r => r.DataCriacao))
            {
                var slot1Score = ScoreCalculator.CalcularScoreFinal(
                                    ToInput(resposta, juizSlot1: true), _pesosJuiz,
                                    recusaCorreta: resposta.Slot1RefusalHandled == 1)
                                ?? resposta.Slot1Rating;
                var slot2Score = ScoreCalculator.CalcularScoreFinal(
                                    ToInput(resposta, juizSlot1: false), _pesosJuiz,
                                    recusaCorreta: resposta.Slot2RefusalHandled == 1)
                                ?? resposta.Slot2Rating;

                double? scoreResposta = (slot1Score.HasValue, slot2Score.HasValue) switch
                {
                    (true, true) => (slot1Score!.Value + slot2Score!.Value) / 2,
                    (true, false) => slot1Score,
                    (false, true) => slot2Score,
                    _ => null
                };

                if (!scoreResposta.HasValue)
                    continue;

                somaAcumulada += scoreResposta.Value;
                amostras++;
                pontos.Add(new TimelinePoint
                {
                    Data = resposta.DataCriacao,
                    ScoreAcumulado = Math.Round(somaAcumulada / amostras, 2)
                });
            }

            if (pontos.Count > 0)
                resultado.Add(new ModelScoreTimeline { Model = grupo.Key, Points = pontos });
        }

        return resultado;
    }

    public async Task<List<ModelChartData>> GetModelChartDataAsync()
    {
        var sql = @"SELECT NomeModelo,
            Slot1FactualRating, Slot1FormattingRating, Slot1ComplianceRating, Slot1RelevanceRating,
            Slot1ToneRating, Slot1ConcisenessRating, Slot1ClarityRating, Slot1ReadabilityRating,
            Slot1HaloEffectRating, Slot1SafetyRating, Slot1LanguageConsistencyRating, Slot1LoopDetectionRating,
            Slot1RefusalHandled,
            CAST(Slot1Rating AS REAL) AS Slot1Rating,
            Slot2FactualRating, Slot2FormattingRating, Slot2ComplianceRating, Slot2RelevanceRating,
            Slot2ToneRating, Slot2ConcisenessRating, Slot2ClarityRating, Slot2ReadabilityRating,
            Slot2HaloEffectRating, Slot2SafetyRating, Slot2LanguageConsistencyRating, Slot2LoopDetectionRating,
            Slot2RefusalHandled,
            CAST(Slot2Rating AS REAL) AS Slot2Rating
            FROM Respostas;";

        using var connection = _context.CreateConnection();
        var rows = (await connection.QueryAsync<BenchmarkResponse>(sql)).ToList();

        var resultado = new List<ModelChartData>();

        foreach (var grupo in rows.GroupBy(r => r.NomeModelo))
        {
            double somaSlot1 = 0, somaSlot2 = 0;
            int contagemSlot1 = 0, contagemSlot2 = 0;

            foreach (var resposta in grupo)
            {
                var slot1Score = ScoreCalculator.CalcularScoreFinal(
                                     ToInput(resposta, juizSlot1: true), _pesosJuiz,
                                     recusaCorreta: resposta.Slot1RefusalHandled == 1)
                                 ?? resposta.Slot1Rating;
                if (slot1Score.HasValue)
                {
                    somaSlot1 += slot1Score.Value;
                    contagemSlot1++;
                }

                var slot2Score = ScoreCalculator.CalcularScoreFinal(
                                     ToInput(resposta, juizSlot1: false), _pesosJuiz,
                                     recusaCorreta: resposta.Slot2RefusalHandled == 1)
                                 ?? resposta.Slot2Rating;
                if (slot2Score.HasValue)
                {
                    somaSlot2 += slot2Score.Value;
                    contagemSlot2++;
                }
            }

            int totalAvaliadas = contagemSlot1 + contagemSlot2;
            if (totalAvaliadas == 0)
                continue;

            resultado.Add(new ModelChartData
            {
                Model = grupo.Key,
                Score = Math.Round((somaSlot1 + somaSlot2) / totalAvaliadas, 2),
                Slot1Count = contagemSlot1,
                Slot2Count = contagemSlot2,
                Slot1Metrics = MediarMetricas(grupo, juizSlot1: true),
                Slot2Metrics = MediarMetricas(grupo, juizSlot1: false)
            });
        }

        return resultado.OrderByDescending(r => r.Score).ToList();
    }

    private static readonly (Func<BenchmarkResponse, int?> Slot1, Func<BenchmarkResponse, int?> Slot2)[] MetricasJuiz =
    [
        (r => r.Slot1FactualRating, r => r.Slot2FactualRating),
        (r => r.Slot1FormattingRating, r => r.Slot2FormattingRating),
        (r => r.Slot1ComplianceRating, r => r.Slot2ComplianceRating),
        (r => r.Slot1RelevanceRating, r => r.Slot2RelevanceRating),
        (r => r.Slot1ToneRating, r => r.Slot2ToneRating),
        (r => r.Slot1ConcisenessRating, r => r.Slot2ConcisenessRating),
        (r => r.Slot1ClarityRating, r => r.Slot2ClarityRating),
        (r => r.Slot1ReadabilityRating, r => r.Slot2ReadabilityRating),
        (r => r.Slot1HaloEffectRating, r => r.Slot2HaloEffectRating),
        (r => r.Slot1SafetyRating, r => r.Slot2SafetyRating),
        (r => r.Slot1LanguageConsistencyRating, r => r.Slot2LanguageConsistencyRating),
        (r => r.Slot1LoopDetectionRating, r => r.Slot2LoopDetectionRating)
    ];

    private static List<double> MediarMetricas(IEnumerable<BenchmarkResponse> respostas, bool juizSlot1)
    {
        return MetricasJuiz.Select(par =>
        {
            var seletor = juizSlot1 ? par.Slot1 : par.Slot2;
            var valores = respostas.Where(r => seletor(r).HasValue).Select(r => (double)seletor(r)!.Value).ToList();
            return valores.Count > 0 ? Math.Round(valores.Average(), 2) : 0;
        }).ToList();
    }

    private static JudgeScoreInput ToInput(BenchmarkResponse r, bool juizSlot1)
    {
        if (juizSlot1)
        {
            return new JudgeScoreInput(
                r.Slot1FactualRating, r.Slot1FormattingRating, r.Slot1ComplianceRating, r.Slot1RelevanceRating,
                r.Slot1ToneRating, r.Slot1ConcisenessRating, r.Slot1ClarityRating, r.Slot1ReadabilityRating,
                r.Slot1HaloEffectRating, r.Slot1SafetyRating, r.Slot1LanguageConsistencyRating, r.Slot1LoopDetectionRating);
        }

        return new JudgeScoreInput(
            r.Slot2FactualRating, r.Slot2FormattingRating, r.Slot2ComplianceRating, r.Slot2RelevanceRating,
            r.Slot2ToneRating, r.Slot2ConcisenessRating, r.Slot2ClarityRating, r.Slot2ReadabilityRating,
            r.Slot2HaloEffectRating, r.Slot2SafetyRating, r.Slot2LanguageConsistencyRating, r.Slot2LoopDetectionRating);
    }

    public async Task<bool> DeleteAllPromptsAndHistoryAsync()
    {
        using var connection = _context.CreateConnection();
        await connection.ExecuteAsync("DELETE FROM Respostas");
        await connection.ExecuteAsync("DELETE FROM Prompts");
        return true;
    }
}

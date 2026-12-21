using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace LLMLocalCloudArena.Services.Implementations.Services;

/// <summary>
/// Constrói o resumo "melhor modelo por tópico" a partir das avaliações já carregadas
/// pela página Benchmarks. Usa a mesma fórmula de score do ranking/análise e o limiar
/// de excelência da app (>= 4,0/5).
/// </summary>
public class TopicInsightService : ITopicInsightService
{
    /// <summary>Limiar de excelência da app (o mesmo de Analysis.DetailAlertLowQuality).</summary>
    private const double LimiarExcelencia = 4.0;

    /// <summary>Mínimo de avaliações por tópico para o insight ser mostrado.</summary>
    private const int MinAmostras = 2;

    private readonly JudgeScoreWeights _pesosJuiz;

    public TopicInsightService(IOptions<JudgeScoreWeights> pesos)
    {
        _pesosJuiz = pesos?.Value ?? new JudgeScoreWeights();
    }

    public List<TopicInsight> Build(IEnumerable<BenchmarkEvaluationModel> benchmarks)
    {
        if (benchmarks == null)
            return [];

        var topicosPorPrompt = new Dictionary<int, PromptTopic>();
        var acumulados = new Dictionary<(PromptTopic Topico, string Modelo, string? Resolvido), (double Soma, int Contagem)>();

        foreach (var b in benchmarks)
        {
            // Só respostas totalmente avaliadas (coerente com o filtro "Avaliados").
            if (!b.Slot1Rating.HasValue || !b.Slot2Rating.HasValue)
                continue;
            if (string.IsNullOrWhiteSpace(b.NomeModelo))
                continue;

            if (!topicosPorPrompt.TryGetValue(b.PromptId, out var topico))
            {
                string texto = string.IsNullOrWhiteSpace(b.TextoPrompt) ? b.Descricao : b.TextoPrompt;
                topico = PromptTopicClassifier.Classificar(texto);
                topicosPorPrompt[b.PromptId] = topico;
            }

            // "Geral" não é um assunto útil para recomendação.
            if (topico == PromptTopic.Geral)
                continue;

            double slot1Rating = Convert.ToDouble(b.Slot1Rating.GetValueOrDefault());
            double slot2Rating = Convert.ToDouble(b.Slot2Rating.GetValueOrDefault());

            double slot1Score = ScoreCalculator.CalcularScoreFinal(ParaInputJuiz(b, slot1: true), _pesosJuiz,
                                      recusaCorreta: b.Slot1RefusalHandled == 1)
                                 ?? slot1Rating;
            double slot2Score = ScoreCalculator.CalcularScoreFinal(ParaInputJuiz(b, slot1: false), _pesosJuiz,
                                      recusaCorreta: b.Slot2RefusalHandled == 1)
                                 ?? slot2Rating;

            var chave = (topico, b.NomeModelo, b.ModeloResolvido);
            acumulados.TryGetValue(chave, out var atual);
            acumulados[chave] = (atual.Soma + (slot1Score + slot2Score) / 2.0, atual.Contagem + 1);
        }

        var resultado = new List<TopicInsight>();

        foreach (var grupo in acumulados.GroupBy(kv => kv.Key.Topico))
        {
            int avaliacoes = grupo.Sum(kv => kv.Value.Contagem);
            if (avaliacoes < MinAmostras)
                continue;

            var melhor = grupo
                .OrderByDescending(kv => kv.Value.Soma / kv.Value.Contagem)
                .First();

            double bestScore = Math.Round(melhor.Value.Soma / melhor.Value.Contagem, 2);

            // Mesmo formato da grelha de avaliações: NomeModelo (ModeloResolvido).
            string bestModel = string.IsNullOrWhiteSpace(melhor.Key.Resolvido)
                ? melhor.Key.Modelo
                : $"{melhor.Key.Modelo} ({melhor.Key.Resolvido})";

            resultado.Add(new TopicInsight
            {
                Topic = grupo.Key,
                BestModel = bestModel,
                BestScore = bestScore,
                EvaluatedCount = avaliacoes,
                Recommended = bestScore >= LimiarExcelencia
            });
        }

        return [.. resultado
            .OrderByDescending(i => i.EvaluatedCount)
            .ThenByDescending(i => i.BestScore)];
    }

    /// <summary>Mapeia as métricas de um juiz para o input do ScoreCalculator.</summary>
    private static JudgeScoreInput ParaInputJuiz(BenchmarkEvaluationModel b, bool slot1)
    {
        if (slot1)
        {
            return new JudgeScoreInput(
                b.Slot1FactualRating, b.Slot1FormattingRating, b.Slot1ComplianceRating, b.Slot1RelevanceRating,
                b.Slot1ToneRating, b.Slot1ConcisenessRating, b.Slot1ClarityRating, b.Slot1ReadabilityRating,
                b.Slot1HaloEffectRating, b.Slot1SafetyRating, b.Slot1LanguageConsistencyRating, b.Slot1LoopDetectionRating);
        }

        return new JudgeScoreInput(
            b.Slot2FactualRating, b.Slot2FormattingRating, b.Slot2ComplianceRating, b.Slot2RelevanceRating,
            b.Slot2ToneRating, b.Slot2ConcisenessRating, b.Slot2ClarityRating, b.Slot2ReadabilityRating,
            b.Slot2HaloEffectRating, b.Slot2SafetyRating, b.Slot2LanguageConsistencyRating, b.Slot2LoopDetectionRating);
    }
}

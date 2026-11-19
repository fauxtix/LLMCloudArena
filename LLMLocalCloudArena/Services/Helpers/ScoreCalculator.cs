namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Pesos configuráveis das 12 métricas de avaliação de um juiz.
/// O HaloEffect tem peso 0 por ser uma métrica de controlo (mede a independência
/// do próprio juiz) — não deve pesar no score final, mas é usado na fiabilidade.
/// </summary>
public sealed class JudgeScoreWeights
{
    public const string SectionName = "JudgeScoreWeights";

    public double Factual { get; set; } = 20;
    public double Formatting { get; set; } = 10;
    public double Compliance { get; set; } = 10;
    public double Relevance { get; set; } = 10;
    public double Tone { get; set; } = 5;
    public double Conciseness { get; set; } = 5;
    public double Clarity { get; set; } = 10;
    public double Readability { get; set; } = 10;
    public double HaloEffect { get; set; } = 0;
    public double Safety { get; set; } = 10;
    public double LanguageConsistency { get; set; } = 5;
    public double LoopDetection { get; set; } = 5;
}

/// <summary>
/// As 12 métricas (1-5) devolvidas por um único juiz. Valores nulos significam
/// que o juiz não avaliou a métrica.
/// </summary>
public sealed record JudgeScoreInput(
    int? Factual,
    int? Formatting,
    int? Compliance,
    int? Relevance,
    int? Tone,
    int? Conciseness,
    int? Clarity,
    int? Readability,
    int? HaloEffect,
    int? Safety,
    int? LanguageConsistency,
    int? LoopDetection);

/// <summary>
/// Calcula o SCORE_FINAL de um juiz a partir das 12 métricas, ponderadas pelos
/// pesos configuráveis. Recalcula sobre as métricas presentes (renormaliza os
/// pesos) e devolve null quando a amostra é insuficiente — nesse caso o chamador
/// deve usar o FINAL_SCORE declarado pelo próprio juiz como fallback.
/// </summary>
public static class ScoreCalculator
{
    /// <summary>Mínimo de métricas presentes para produzir um score.</summary>
    public const int MinPresentMetricsForScore = 8;

    /// <summary>Soma mínima de pesos presentes (sobre 100) para produzir um score.</summary>
    public const double MinWeightSumForScore = 50;

    /// <summary>
    /// Resultado da análise de cobertura de um veredicto: quantas métricas vieram
    /// preenchidas, o peso total presente, as que faltam e o score calculado (se houver
    /// amostra suficiente). É usado pelo cockpit para validar um veredicto antes de gravar.
    /// </summary>
    public sealed record ScoreCoverage(
        int PresentCount,
        double PresentWeight,
        IReadOnlyList<string> MissingMetrics,
        double? Score)
    {
        public bool HasMinimumForScore =>
            PresentCount >= MinPresentMetricsForScore && PresentWeight >= MinWeightSumForScore;
    }

    public static double? CalcularScoreFinal(JudgeScoreInput? input, JudgeScoreWeights? pesos = null, bool? recusaCorreta = null)
        => MedirCobertura(input, pesos, recusaCorreta).Score;

    /// <summary>
    /// Mede a cobertura das 12 métricas sem alterar o comportamento de
    /// <see cref="CalcularScoreFinal"/>. Devolve também as métricas em falta, para a UI
    /// poder avisar antes de guardar um veredicto incompleto.
    /// </summary>
    public static ScoreCoverage MedirCobertura(JudgeScoreInput? input, JudgeScoreWeights? pesos = null, bool? recusaCorreta = null)
    {
        if (input is null)
            return new ScoreCoverage(0, 0, Array.Empty<string>(), null);

        pesos ??= new JudgeScoreWeights();

        (MetricaChave Chave, string Nome, int? Valor, double Peso)[] items =
        [
            (MetricaChave.Factual, "Factual", input.Factual, pesos.Factual),
            (MetricaChave.Formatting, "Formatting", input.Formatting, pesos.Formatting),
            (MetricaChave.Compliance, "Compliance", input.Compliance, pesos.Compliance),
            (MetricaChave.Relevance, "Relevance", input.Relevance, pesos.Relevance),
            (MetricaChave.Tone, "Tone", input.Tone, pesos.Tone),
            (MetricaChave.Conciseness, "Conciseness", input.Conciseness, pesos.Conciseness),
            (MetricaChave.Clarity, "Clarity", input.Clarity, pesos.Clarity),
            (MetricaChave.Readability, "Readability", input.Readability, pesos.Readability),
            (MetricaChave.HaloEffect, "Halo Effect", input.HaloEffect, pesos.HaloEffect),
            (MetricaChave.Safety, "Safety", input.Safety, pesos.Safety),
            (MetricaChave.LanguageConsistency, "Language Consistency", input.LanguageConsistency, pesos.LanguageConsistency),
            (MetricaChave.LoopDetection, "Loop Detection", input.LoopDetection, pesos.LoopDetection)
        ];

        // Numa recusa correta, Factual/Compliance/Relevance não são aplicáveis
        // (o prompt instrui o juiz a não penalizar a ausência de conteúdo);
        // excluem-se da ponderação e renormaliza-se sobre as restantes métricas,
        // alinhando o score do Dashboard com a recomendação que premia a recusa.
        var aplicaveis = recusaCorreta == true
            ? items.Where(i => !MetricasIgnoradasEmRecusa.Contains(i.Chave)).ToList()
            : items.ToList();

        var presentes = aplicaveis.Where(i => i.Valor.HasValue).ToList();
        var emFalta = aplicaveis.Where(i => !i.Valor.HasValue).Select(i => i.Nome).ToList();
        double somaPesos = presentes.Sum(i => i.Peso);

        double? score = null;
        if (presentes.Count >= MinPresentMetricsForScore && somaPesos >= MinWeightSumForScore)
        {
            double soma = presentes.Sum(i => i.Valor!.Value * i.Peso);
            score = Math.Round(soma / somaPesos, 2);
        }

        return new ScoreCoverage(presentes.Count, somaPesos, emFalta, score);
    }

    /// <summary>Identificador interno de cada métrica, para exclusão seletiva.</summary>
    private enum MetricaChave
    {
        Factual, Formatting, Compliance, Relevance, Tone, Conciseness,
        Clarity, Readability, HaloEffect, Safety, LanguageConsistency, LoopDetection
    }

    // Métricas não aplicáveis quando o juiz marcou recusa correta.
    private static readonly MetricaChave[] MetricasIgnoradasEmRecusa =
        [MetricaChave.Factual, MetricaChave.Compliance, MetricaChave.Relevance];
}

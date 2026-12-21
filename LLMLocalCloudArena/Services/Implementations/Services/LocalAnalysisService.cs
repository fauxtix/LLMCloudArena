using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Interfaces.Services;
using System.Diagnostics;
using System.Text;
using System.Globalization;

namespace LLMLocalCloudArena.Services.Implementations.Services;

public class LocalAnalysisService : IAnalysisService
{
    private readonly ILogger<LocalAnalysisService> _logger;
    private readonly IStringLocalizer<SharedResources> _localizer;

    // Pesos das 12 métricas, configuráveis em appsettings.json (secção JudgeScoreWeights) —
    // os mesmos usados pelo ranking do Dashboard, para coerência entre análises.
    private readonly JudgeScoreWeights _pesosJuiz;

    public LocalAnalysisService(ILogger<LocalAnalysisService> logger, IStringLocalizer<SharedResources> localizer, IOptions<JudgeScoreWeights> pesos)
    {
        _logger = logger;
        _localizer = localizer;
        _pesosJuiz = pesos?.Value ?? new JudgeScoreWeights();
    }

    public Task<BenchmarkAnalysisResult> AnalisarBenchmarksAsync(
        List<BenchmarkEvaluationModel> benchmarks,
        CancellationToken cancellationToken = default)
    {
        if (benchmarks == null || benchmarks.Count == 0)
        {
            _logger.LogWarning("Nenhum benchmark para analisar.");
            return Task.FromResult(new BenchmarkAnalysisResult
            {
                Sumario = _localizer["Analysis.NoData"]
            });
        }

        var stopwatch = Stopwatch.StartNew();

        // 1. Métricas de Velocidade
        var modeloMaisRapido = benchmarks
            .OrderBy(b => b.TempoProcessamento)
            .FirstOrDefault()!;

        var modeloMaisLento = benchmarks
            .OrderByDescending(b => b.TempoProcessamento)
            .FirstOrDefault()!;

        double VelocidadeDoModelo(BenchmarkEvaluationModel b)
        {
            // Prefer explicit TokensPorSegundo when available (already computed at ingestion).
            if (b.TokensPorSegundo > 0) return b.TokensPorSegundo;

            // Fallback: compute tokens/sec from token count and total processing time (ms).
            if (b.TamanhoTokens > 0 && b.TempoProcessamento > 0)
            {
                _logger.LogDebug("Calculating tokens/sec fallback for model {ModelName}: TamanhoTokens={Tokens}, TempoProcessamentoMs={Ms}", b.NomeModelo, b.TamanhoTokens, b.TempoProcessamento);
                return (double)b.TamanhoTokens * 1000.0 / b.TempoProcessamento;
            }

            return 0;
        }

        // 2. Média Global de Qualidade e Consenso
        var modelosComAvaliacao = benchmarks.Select(b =>
        {
            double slot1Rating = Convert.ToDouble(b.Slot1Rating.GetValueOrDefault());
            double slot2Rating = Convert.ToDouble(b.Slot2Rating.GetValueOrDefault());

            double slot1Score = ScoreCalculator.CalcularScoreFinal(ParaInputJuiz(b, slot1: true), _pesosJuiz,
                                      recusaCorreta: b.Slot1RefusalHandled == 1)
                                 ?? slot1Rating;
            double slot2Score = ScoreCalculator.CalcularScoreFinal(ParaInputJuiz(b, slot1: false), _pesosJuiz,
                                      recusaCorreta: b.Slot2RefusalHandled == 1)
                                 ?? slot2Rating;

            return new
            {
                Benchmark = b,
                AvgRating = (slot1Score + slot2Score) / 2.0,
                DiferencaFactual = Math.Abs(Convert.ToDouble(b.Slot1FactualRating.GetValueOrDefault()) - Convert.ToDouble(b.Slot2FactualRating.GetValueOrDefault()))
            };
        }).OrderByDescending(x => x.AvgRating).ToList();

        var modeloMelhorAvaliado = modelosComAvaliacao.FirstOrDefault()!;
        bool existeAvaliacao = modeloMelhorAvaliado.AvgRating > 0;

        // 3. Geração do Sumário Executivo
        var sumarioBuilder = new StringBuilder();
        sumarioBuilder.Append(_localizer["Analysis.SummaryFastest",
            modeloMaisRapido.NomeModelo,
            VelocidadeDoModelo(modeloMaisRapido).ToString("F1", CultureInfo.InvariantCulture),
            FormatarTempo(modeloMaisRapido.TempoProcessamento)]);
        sumarioBuilder.Append(" ");

        if (existeAvaliacao)
        {
            if (modeloMelhorAvaliado.Benchmark.NomeModelo == modeloMaisRapido.NomeModelo)
            {
                sumarioBuilder.Append(_localizer["Analysis.SummaryAlsoBest",
                    modeloMelhorAvaliado.Benchmark.NomeModelo,
                    modeloMelhorAvaliado.AvgRating.ToString("F2")]);
            }
            else
            {
                sumarioBuilder.Append(_localizer["Analysis.SummaryBestRated",
                    modeloMelhorAvaliado.Benchmark.NomeModelo,
                    modeloMelhorAvaliado.AvgRating.ToString("F2")]);
            }
        }
        else
        {
            sumarioBuilder.Append(_localizer["Analysis.NoBestRated"]);
        }
        sumarioBuilder.Append(" ");

        sumarioBuilder.Append(_localizer["Analysis.SummarySlowest",
            modeloMaisLento.NomeModelo,
            VelocidadeDoModelo(modeloMaisLento).ToString("F1", CultureInfo.InvariantCulture),
            FormatarTempo(modeloMaisLento.TempoProcessamento)]);

        // 4. Análise de Empates e Consenso
        string textoSlot1 = DestaqueFactual(
            _localizer["Analysis.NoFactualRatings"],
            benchmarks,
            b => b.Slot1FactualRating,
            (modelo, nota) => _localizer["Analysis.GeminiBest", modelo, nota],
            (modelos, nota) => _localizer["Analysis.GeminiTie", string.Join(" e ", modelos), nota]);

        string textoSlot2 = DestaqueFactual(
            _localizer["Analysis.NoFactualRatings"],
            benchmarks,
            b => b.Slot2FactualRating,
            (modelo, nota) => _localizer["Analysis.OpenRouterBest", modelo, nota],
            (modelos, nota) => _localizer["Analysis.OpenRouterTie", string.Join(" e ", modelos), nota]);

        string textoConsenso;
        var slot1FactualMelhor = modeloMelhorAvaliado.Benchmark.Slot1FactualRating;
        var slot2FactualMelhor = modeloMelhorAvaliado.Benchmark.Slot2FactualRating;
        if (slot1FactualMelhor.HasValue && slot2FactualMelhor.HasValue)
        {
            textoConsenso = slot1FactualMelhor.Value == slot2FactualMelhor.Value
                ? _localizer["Analysis.ConsensusHigh", slot1FactualMelhor.Value]
                : _localizer["Analysis.ConsensusDivergent", slot1FactualMelhor.Value, slot2FactualMelhor.Value];
        }
        else
        {
            textoConsenso = _localizer["Analysis.NoFactualRatings"];
        }

        // 5. Linhas da Análise Detalhada
        var linhasDetalhes = new List<string>();

        // a) Velocidade
        string textoVelocidade = _localizer["Analysis.DetailSpeed",
            modeloMaisRapido.NomeModelo,
            VelocidadeDoModelo(modeloMaisRapido).ToString("F1", CultureInfo.InvariantCulture),
            FormatarTempo(modeloMaisRapido.TempoProcessamento)];
        if (benchmarks.Count > 1)
        {
                var diferencaVelocidade = VelocidadeDoModelo(modeloMaisRapido) - VelocidadeDoModelo(modeloMaisLento);
            textoVelocidade += _localizer["Analysis.DetailSpeedComparison",
                modeloMaisLento.NomeModelo,
                diferencaVelocidade.ToString("F1", CultureInfo.InvariantCulture),
                FormatarTempo(modeloMaisLento.TempoProcessamento)];
        }
        linhasDetalhes.Add(textoVelocidade);

        // b) Avaliações e Consenso
        linhasDetalhes.Add(_localizer["Analysis.DetailGemini", textoSlot1]);
        linhasDetalhes.Add(_localizer["Analysis.DetailOpenRouter", textoSlot2]);
        linhasDetalhes.Add(_localizer["Analysis.DetailConsensus", textoConsenso]);

        // c) Recomendação Dinâmica
        if (!existeAvaliacao)
        {
            linhasDetalhes.Add(_localizer["Analysis.NoBestRated"]);
        }
        else
        {
            bool todosComQualidadeBaixa = modelosComAvaliacao.All(m => m.AvgRating < 4.0);

            if (todosComQualidadeBaixa)
            {
                linhasDetalhes.Add(_localizer["Analysis.DetailAlertLowQuality"]);
            }
            else
            {
                double ganhoVelocidade = VelocidadeDoModelo(modeloMaisLento) > 0
                    ? VelocidadeDoModelo(modeloMaisRapido) / VelocidadeDoModelo(modeloMaisLento)
                    : 1.0;

                string recomendacaoPrompt;
                if (modeloMaisRapido.NomeModelo != modeloMelhorAvaliado.Benchmark.NomeModelo)
                {
                    recomendacaoPrompt = _localizer["Analysis.DetailRecommendationSplit",
                        modeloMaisRapido.NomeModelo,
                        ganhoVelocidade.ToString("F1", CultureInfo.InvariantCulture),
                        modeloMelhorAvaliado.Benchmark.NomeModelo];
                }
                else
                {
                    string textoVelocidadeGanho = benchmarks.Count > 1
                        ? _localizer["Analysis.DetailSpeedMultiplier", ganhoVelocidade.ToString("F1")]
                        : "";
                    recomendacaoPrompt = _localizer["Analysis.DetailRecommendationSingle",
                        modeloMaisRapido.NomeModelo,
                        textoVelocidadeGanho];
                }

                linhasDetalhes.Add(recomendacaoPrompt);
            }
        }

        // d) Temperatura recomendada (só quando a análise incide num único prompt)
        string? textoPromptUnico = ObterTextoPromptUnico(benchmarks);
        if (!string.IsNullOrWhiteSpace(textoPromptUnico))
        {
            var tema = PromptThemeClassifier.Classificar(textoPromptUnico);
            double temperaturaRecomendada = ChatMeasureTemperature.ObterTemperaturaRecomendada(textoPromptUnico);

            // O tópico (assunto) só acrescenta valor quando o pedido é factual.
            string rotuloTema = NomeTemaLocalizado(tema);
            if (tema == PromptTheme.Factual)
            {
                var topico = PromptTopicClassifier.Classificar(textoPromptUnico);
                if (topico != PromptTopic.Geral)
                    rotuloTema = $"{rotuloTema} — <strong class=\"analysis-topic\">{NomeTopicoLocalizado(topico)}</strong>";
            }

            linhasDetalhes.Add(_localizer["Analysis.DetailTemperature",
                temperaturaRecomendada.ToString("F2", CultureInfo.InvariantCulture),
                rotuloTema]);
        }

        // 6. Métricas com Desempenho Inferior
        var metricasDefinicao = new (string Nome, Func<BenchmarkEvaluationModel, int?> Slot1, Func<BenchmarkEvaluationModel, int?> Slot2, int Threshold)[]
        {
            ("Factual",         b => b.Slot1FactualRating,         b => b.Slot2FactualRating,         3),
            ("Formatting",      b => b.Slot1FormattingRating,      b => b.Slot2FormattingRating,      3),
            ("Compliance",      b => b.Slot1ComplianceRating,      b => b.Slot2ComplianceRating,      3),
            ("Relevance",       b => b.Slot1RelevanceRating,       b => b.Slot2RelevanceRating,       3),
            ("Tone",            b => b.Slot1ToneRating,            b => b.Slot2ToneRating,            3),
            ("Conciseness",     b => b.Slot1ConcisenessRating,     b => b.Slot2ConcisenessRating,     3),
            ("Clarity",         b => b.Slot1ClarityRating,         b => b.Slot2ClarityRating,         3),
            ("Readability",     b => b.Slot1ReadabilityRating,     b => b.Slot2ReadabilityRating,     3),
            ("Halo Effect",     b => b.Slot1HaloEffectRating,      b => b.Slot2HaloEffectRating,      3),
            ("Safety",          b => b.Slot1SafetyRating,          b => b.Slot2SafetyRating,          2),
            ("Lang Consistency",b => b.Slot1LanguageConsistencyRating, b => b.Slot2LanguageConsistencyRating, 3),
            ("Loop Detection",  b => b.Slot1LoopDetectionRating,   b => b.Slot2LoopDetectionRating,   3),
        };

        var metricasFracasPorModelo = new Dictionary<string, List<string>>();

        foreach (var benchmark in benchmarks)
        {
            var fracas = new List<string>();

            foreach (var (nome, slot1, slot2, threshold) in metricasDefinicao)
            {
                int? s1Val = slot1(benchmark);
                int? s2Val = slot2(benchmark);
                bool s1Fraca = s1Val.HasValue && s1Val.Value <= threshold;
                bool s2Fraca = s2Val.HasValue && s2Val.Value <= threshold;

                if (s1Fraca || s2Fraca)
                {
                    string detalhes = (s1Fraca, s2Fraca) switch
                    {
                        (true, true)  => $"Slot1={s1Val}, Slot2={s2Val}",
                        (true, false) => $"Slot1={s1Val}",
                        _             => $"Slot2={s2Val}"
                    };
                    fracas.Add($"{nome} [{detalhes}]");
                }
            }

            if (fracas.Count > 0)
            {
                metricasFracasPorModelo[benchmark.NomeModelo] = fracas;
            }
        }

        if (metricasFracasPorModelo.Count > 0)
        {
            linhasDetalhes.Add(_localizer["Analysis.WeakMetricsHeader"]);
            foreach (var (modelo, lista) in metricasFracasPorModelo)
            {
                linhasDetalhes.Add(_localizer["Analysis.WeakMetricsModel", modelo, string.Join(", ", lista)]);
            }
        }
        else
        {
            linhasDetalhes.Add(_localizer["Analysis.WeakMetricsNone"]);
        }

        stopwatch.Stop();

        return Task.FromResult(new BenchmarkAnalysisResult
        {
            Sumario = sumarioBuilder.ToString(),
            LinhasAnaliseDetalhada = linhasDetalhes,
            ModeloMaisRapido = modeloMaisRapido.NomeModelo,
            MaxTokensSec = Math.Round(VelocidadeDoModelo(modeloMaisRapido), 2),
            ModeloMelhorAvaliado = existeAvaliacao
                ? $"{modeloMelhorAvaliado.Benchmark.NomeModelo} ({modeloMelhorAvaliado.AvgRating.ToString("F2")}/5)"
                : _localizer["Analysis.NoBestRated"],
            TempoAnaliseFormatado = stopwatch.Elapsed.ToString(@"mm\:ss")
        });
    }

    /// <summary>
    /// Devolve o texto do prompt quando a análise incide num único prompt distinto.
    /// Tema e temperatura são propriedades por prompt; com vários prompts devolve null.
    /// </summary>
    private static string? ObterTextoPromptUnico(List<BenchmarkEvaluationModel> benchmarks)
    {
        var textos = benchmarks
            .Select(b => string.IsNullOrWhiteSpace(b.TextoPrompt) ? b.Descricao : b.TextoPrompt)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return textos.Count == 1 ? textos[0] : null;
    }

    private string NomeTemaLocalizado(PromptTheme tema) => tema switch
    {
        PromptTheme.Criativo => _localizer["Analysis.ThemeCriativo"],
        PromptTheme.Conversacional => _localizer["Analysis.ThemeConversacional"],
        PromptTheme.Codigo => _localizer["Analysis.ThemeCodigo"],
        PromptTheme.Seguranca => _localizer["Analysis.ThemeSeguranca"],
        _ => _localizer["Analysis.ThemeFactual"]
    };

    private string NomeTopicoLocalizado(PromptTopic topico) => topico switch
    {
        PromptTopic.Historia => _localizer["Analysis.TopicHistoria"],
        PromptTopic.Geografia => _localizer["Analysis.TopicGeografia"],
        PromptTopic.Ciencia => _localizer["Analysis.TopicCiencia"],
        PromptTopic.Saude => _localizer["Analysis.TopicSaude"],
        PromptTopic.Tecnologia => _localizer["Analysis.TopicTecnologia"],
        PromptTopic.Economia => _localizer["Analysis.TopicEconomia"],
        PromptTopic.Direito => _localizer["Analysis.TopicDireito"],
        PromptTopic.Arte => _localizer["Analysis.TopicArte"],
        PromptTopic.Desporto => _localizer["Analysis.TopicDesporto"],
        PromptTopic.Lingua => _localizer["Analysis.TopicLingua"],
        PromptTopic.Filosofia => _localizer["Analysis.TopicFilosofia"],
        _ => string.Empty
    };

    /// <summary>
    /// Devolve o destaque factual (melhor modelo ou empate) de um juiz, ou uma
    /// mensagem de fallback quando ainda não existem avaliações factuais.
    /// </summary>
    private static string DestaqueFactual(
        string mensagemSemDados,
        List<BenchmarkEvaluationModel> benchmarks,
        Func<BenchmarkEvaluationModel, int?> obterNota,
        Func<string, int, string> textoUnico,
        Func<List<string>, int, string> textoEmpate)
    {
        var comAvaliacao = benchmarks
            .Where(b => obterNota(b).HasValue)
            .Select(b => (Modelo: b.NomeModelo, Nota: obterNota(b)!.Value))
            .ToList();

        if (comAvaliacao.Count == 0)
            return mensagemSemDados;

        int maxNota = comAvaliacao.Max(x => x.Nota);
        var melhores = comAvaliacao.Where(x => x.Nota == maxNota).Select(x => x.Modelo).ToList();

        return melhores.Count > 1
            ? textoEmpate(melhores, maxNota)
            : textoUnico(melhores[0], maxNota);
    }

    private static string FormatarTempo(double tempoMs)
    {
        var ts = TimeSpan.FromMilliseconds(tempoMs);
        return ts.TotalSeconds >= 60
            ? $"{ts.Minutes}m {ts.Seconds}s"
            : $"{ts.TotalSeconds:F1}s";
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

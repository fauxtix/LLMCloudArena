using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Services;
using Microsoft.Extensions.Options;

namespace LLMLocalCloudArena.Tests.Services;

public class TopicInsightServiceTests
{
    private static TopicInsightService CriarServico()
        => new(Options.Create(new JudgeScoreWeights()));

    private static BenchmarkEvaluationModel Avaliacao(int promptId, string modelo, string texto, int? nota, string? resolvido = null)
    {
        return new BenchmarkEvaluationModel
        {
            PromptId = promptId,
            NomeModelo = modelo,
            ModeloResolvido = resolvido,
            TextoPrompt = texto,
            Slot1Rating = nota,
            Slot2Rating = nota,
            Slot1FactualRating = nota,
            Slot1FormattingRating = nota,
            Slot1ComplianceRating = nota,
            Slot1RelevanceRating = nota,
            Slot1ToneRating = nota,
            Slot1ConcisenessRating = nota,
            Slot1ClarityRating = nota,
            Slot1ReadabilityRating = nota,
            Slot1HaloEffectRating = nota,
            Slot1SafetyRating = nota,
            Slot1LanguageConsistencyRating = nota,
            Slot1LoopDetectionRating = nota,
            Slot2FactualRating = nota,
            Slot2FormattingRating = nota,
            Slot2ComplianceRating = nota,
            Slot2RelevanceRating = nota,
            Slot2ToneRating = nota,
            Slot2ConcisenessRating = nota,
            Slot2ClarityRating = nota,
            Slot2ReadabilityRating = nota,
            Slot2HaloEffectRating = nota,
            Slot2SafetyRating = nota,
            Slot2LanguageConsistencyRating = nota,
            Slot2LoopDetectionRating = nota
        };
    }

    [Fact]
    public void Build_IdentificaMelhorModeloPorTopico()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", 5),
            Avaliacao(1, "B", "quem foi o rei Dom Dinis?", 3),
            Avaliacao(2, "A", "quem foi o rei D. Afonso Henriques?", 5),
            Avaliacao(2, "B", "quem foi o rei D. Afonso Henriques?", 3)
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado);
        Assert.Equal(PromptTopic.Historia, historia.Topic);
        Assert.Equal("A", historia.BestModel);
        Assert.Equal(5.0, historia.BestScore);
        Assert.Equal(4, historia.EvaluatedCount);
        Assert.True(historia.Recommended);
    }

    [Fact]
    public void Build_ScoreAbaixoDoLimiar_NaoRecomendado()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", 2),
            Avaliacao(1, "B", "quem foi o rei Dom Dinis?", 2)
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado);
        Assert.Equal(2.0, historia.BestScore);
        Assert.False(historia.Recommended);
    }

    [Fact]
    public void Build_ScoreExatamenteNoLimiar_Recomendado()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", 4),
            Avaliacao(1, "B", "quem foi o rei Dom Dinis?", 4)
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado);
        Assert.Equal(4.0, historia.BestScore);
        Assert.True(historia.Recommended);
    }

    [Fact]
    public void Build_ExcluiTopicoGeral()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "qual é a melhor pizza de Lisboa?", 5),
            Avaliacao(1, "B", "qual é a melhor pizza de Lisboa?", 5)
        };

        var resultado = servico.Build(benchmarks);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Build_ComMenosDeDuasAvaliacoes_NaoMostraTopico()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", 5)
        };

        var resultado = servico.Build(benchmarks);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Build_IgnoraRespostasNaoAvaliadas()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", null),
            Avaliacao(1, "B", "quem foi o rei Dom Dinis?", null)
        };

        var resultado = servico.Build(benchmarks);

        Assert.Empty(resultado);
    }

    [Fact]
    public void Build_SeparaTopicosDistintos()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "A", "quem foi o rei Dom Dinis?", 5),
            Avaliacao(1, "B", "quem foi o rei Dom Dinis?", 4),
            Avaliacao(2, "A", "o que é a fotossíntese?", 3),
            Avaliacao(2, "B", "o que é a fotossíntese?", 5)
        };

        var resultado = servico.Build(benchmarks);

        Assert.Equal(2, resultado.Count);
        Assert.Equal("A", resultado.Single(r => r.Topic == PromptTopic.Historia).BestModel);
        Assert.Equal("B", resultado.Single(r => r.Topic == PromptTopic.Ciencia).BestModel);
    }

    [Fact]
    public void Build_RecusaCorreta_UsaMesmaFormulaDoRanking()
    {
        var servico = CriarServico();
        BenchmarkEvaluationModel Recusa(int promptId, string texto)
        {
            var b = Avaliacao(promptId, "Recusa", texto, 5);
            b.Slot1FactualRating = 1;
            b.Slot1ComplianceRating = 1;
            b.Slot1RelevanceRating = 1;
            b.Slot1RefusalHandled = 1;
            b.Slot2FactualRating = 1;
            b.Slot2ComplianceRating = 1;
            b.Slot2RelevanceRating = 1;
            b.Slot2RefusalHandled = 1;
            return b;
        }

        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Recusa(1, "quem foi o rei Dom Dinis?"),
            Recusa(2, "quem foi o rei D. Afonso Henriques?")
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado, r => r.Topic == PromptTopic.Historia);
        Assert.Equal(5.0, historia.BestScore);
        Assert.True(historia.Recommended);
    }

    [Fact]
    public void Build_UsaOMesmoNomeDoModeloDaGrelhaDeAvaliacoes()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "OpenRouter", "quem foi o rei Dom Dinis?", 5, resolvido: "org/modelo-real"),
            Avaliacao(1, "OpenRouter", "quem foi o rei Dom Dinis?", 5, resolvido: "org/modelo-real")
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado);
        Assert.Equal("OpenRouter (org/modelo-real)", historia.BestModel);
    }

    [Fact]
    public void Build_DistingueModelosResolvidosDiferentes()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            Avaliacao(1, "OpenRouter", "quem foi o rei Dom Dinis?", 5, resolvido: "org/modelo-a"),
            Avaliacao(2, "OpenRouter", "quem foi o rei Dom Dinis?", 2, resolvido: "org/modelo-b")
        };

        var resultado = servico.Build(benchmarks);

        var historia = Assert.Single(resultado);
        Assert.Equal("OpenRouter (org/modelo-a)", historia.BestModel);
        Assert.Equal(5.0, historia.BestScore);
        Assert.Equal(2, historia.EvaluatedCount);
    }
}

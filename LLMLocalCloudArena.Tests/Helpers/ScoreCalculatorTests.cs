using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class ScoreCalculatorTests
{
    [Fact]
    public void CalcularScoreFinal_NullInput_ReturnsNull()
    {
        var result = ScoreCalculator.CalcularScoreFinal(null);
        Assert.Null(result);
    }

    [Fact]
    public void CalcularScoreFinal_TodasMetricasIguais_RetornaMesmoValor()
    {
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4);
        var result = ScoreCalculator.CalcularScoreFinal(input);
        Assert.Equal(4.00, result);
    }

    [Fact]
    public void CalcularScoreFinal_PesosDefault_SomaPonderadaCorreta()
    {
        // Valores (Factual,Formatting,Compliance,Relevance,Tone,Conciseness,Clarity,Readability,Halo,Safety,Lang,Loop)
        var input = new JudgeScoreInput(5, 4, 3, 2, 1, 5, 4, 3, 2, 5, 4, 3);
        var result = ScoreCalculator.CalcularScoreFinal(input, new JudgeScoreWeights());
        // = (5*20 + 4*10 + 3*10 + 2*10 + 1*5 + 5*5 + 4*10 + 3*10 + 2*0 + 5*10 + 4*5 + 3*5)/100 = 375/100
        Assert.Equal(3.75, result);
    }

    [Fact]
    public void CalcularScoreFinal_MenosDeOitoMetricasPresentes_RetornaNull()
    {
        // Apenas 7 métricas com valor (todas as outras null)
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, null, null, null, null, null);
        var result = ScoreCalculator.CalcularScoreFinal(input);
        Assert.Null(result);
    }

    [Fact]
    public void CalcularScoreFinal_SomaPesosMenorQue50_RetornaNull()
    {
        // Pesos customizados baixos mas 8+ métricas presentes
        var pesos = new JudgeScoreWeights
        {
            Factual = 10, Formatting = 4, Compliance = 4, Relevance = 4, Tone = 4,
            Conciseness = 4, Clarity = 4, Readability = 4, Safety = 4,
            HaloEffect = 0, LanguageConsistency = 0, LoopDetection = 0
        };
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, 4, null, 4, 4, 4);
        var result = ScoreCalculator.CalcularScoreFinal(input, pesos);
        Assert.Null(result);
    }

    [Fact]
    public void CalcularScoreFinal_RecusaCorreta_RemoveMetricasNaoAplicaveis()
    {
        // recusaCorreta=true remove Factual/Compliance/Relevance (pesos 20+10+10=40), renormaliza sobre 60
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4);
        var result = ScoreCalculator.CalcularScoreFinal(input, new JudgeScoreWeights(), recusaCorreta: true);
        // 9 métricas presentes, soma pesos = 60, soma pontuada = 4*60 = 240 -> 4.00
        Assert.Equal(4.00, result);
    }

    [Fact]
    public void CalcularScoreFinal_RecusaCorreta_SemMetricasSuficientes_RetornaNull()
    {
        // Só Factual/Compliance/Relevance preenchidas; recusa correta remove-as -> menos de 8 presentes
        var input = new JudgeScoreInput(4, null, 4, null, null, null, null, null, null, null, null, 4);
        var result = ScoreCalculator.CalcularScoreFinal(input, new JudgeScoreWeights(), recusaCorreta: true);
        Assert.Null(result);
    }

    [Fact]
    public void CalcularScoreFinal_ArredondaADuasCasas()
    {
        var input = new JudgeScoreInput(4, 3, 4, 3, 4, 3, 4, 3, 4, 3, 4, 3);
        var result = ScoreCalculator.CalcularScoreFinal(input, new JudgeScoreWeights());
        // soma = 4*20+3*10+4*10+3*10+4*5+3*5+4*10+3*10+4*0+3*10+4*5+3*5
        //     = 80+30+40+30+20+15+40+30+0+30+20+15 = 350 -> 3.50
        Assert.Equal(3.50, result);
    }

    [Fact]
    public void CalcularScoreFinal_PesosNull_UsaDefaults()
    {
        var input = new JudgeScoreInput(5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5);
        var result = ScoreCalculator.CalcularScoreFinal(input, null);
        Assert.Equal(5.00, result);
    }

    [Fact]
    public void MedirCobertura_TodasAsMetricas_DevolveContagemPesoEScore()
    {
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4);
        var coverage = ScoreCalculator.MedirCobertura(input);

        Assert.Equal(12, coverage.PresentCount);
        Assert.Equal(100, coverage.PresentWeight);
        Assert.Empty(coverage.MissingMetrics);
        Assert.Equal(4.00, coverage.Score);
        Assert.True(coverage.HasMinimumForScore);
    }

    [Fact]
    public void MedirCobertura_SeteMetricas_IndicaEmFaltaEScoreNulo()
    {
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, null, null, null, null, null);
        var coverage = ScoreCalculator.MedirCobertura(input);

        Assert.Equal(7, coverage.PresentCount);
        Assert.Equal(5, coverage.MissingMetrics.Count);
        Assert.Null(coverage.Score);
        Assert.False(coverage.HasMinimumForScore);
    }

    [Fact]
    public void MedirCobertura_RecusaCorreta_ExcluiMetricasNaoAplicaveis()
    {
        var input = new JudgeScoreInput(4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4);
        var coverage = ScoreCalculator.MedirCobertura(input, new JudgeScoreWeights(), recusaCorreta: true);

        Assert.Equal(9, coverage.PresentCount);
        Assert.Equal(60, coverage.PresentWeight);
        Assert.Equal(4.00, coverage.Score);
    }

    [Fact]
    public void MedirCobertura_InputNulo_DevolveZero()
    {
        var coverage = ScoreCalculator.MedirCobertura(null);

        Assert.Equal(0, coverage.PresentCount);
        Assert.Equal(0, coverage.PresentWeight);
        Assert.Null(coverage.Score);
    }

    [Fact]
    public void JudgeScoreWeights_DefaultsSomam100()
    {
        var pesos = new JudgeScoreWeights();
        double soma = pesos.Factual + pesos.Formatting + pesos.Compliance + pesos.Relevance
                 + pesos.Tone + pesos.Conciseness + pesos.Clarity + pesos.Readability
                 + pesos.HaloEffect + pesos.Safety + pesos.LanguageConsistency + pesos.LoopDetection;
        Assert.Equal(100, soma);
    }
}

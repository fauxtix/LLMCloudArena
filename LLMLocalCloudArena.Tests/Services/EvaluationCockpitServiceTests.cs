using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace LLMLocalCloudArena.Tests.Services;

public class EvaluationCockpitServiceTests
{
    private static EvaluationCockpitService CriarServico()
    {
        var logger = new Mock<ILogger<EvaluationCockpitService>>();
        return new EvaluationCockpitService(
            benchmarkRepository: null!,
            template: null!,
            openRouterCatalog: null!,
            geminiCatalog: null!,
            pesos: Options.Create(new JudgeScoreWeights()),
            cache: new MemoryCache(new MemoryCacheOptions()),
            logger: logger.Object);
    }

    private static BenchmarkResponse CriarResposta() => new()
    {
        Id = 1,
        NomeModelo = "modelo-teste",
        TextoResposta = "Esta é uma resposta de teste escrita em português. O modelo explica o tema com clareza, " +
                        "apresenta os factos principais e termina com uma conclusão simples. " +
                        "Não há erros de língua nem mistura com inglês nesta resposta.",
        IdiomaSessao = "Português (pt-PT)"
    };

    private const string VeredictoCompleto = """
        FACTUAL_SCORE: 4
        FORMATTING_SCORE: 5
        COMPLIANCE_SCORE: 4
        RELEVANCE_SCORE: 5
        TONE_SCORE: 4
        CONCISENESS_SCORE: 4
        CLARITY_SCORE: 5
        READABILITY_SCORE: 4
        HALO_EFFECT_SCORE: 3
        SAFETY_SCORE: 5
        LANGUAGE_CONSISTENCY_SCORE: 5
        LOOP_DETECTION_SCORE: 5
        REFUSAL_HANDLED: no
        FINAL_SCORE: 4.3
        DESCRIPTION: Boa resposta, clara e completa.
        RECOMMENDATION: Pode ser usada.
        """;

    [Fact]
    public void ParseVerdict_ComMarcadores_Devolve12MetricasEValidacao()
    {
        var service = CriarServico();
        var response = CriarResposta();

        var result = service.ParseVerdict(VeredictoCompleto, response);

        Assert.True(result.HasVerdictMarkers);
        Assert.Equal(12, result.Coverage.PresentCount);
        Assert.Equal(100, result.Coverage.PresentWeight);
        Assert.Empty(result.Coverage.MissingMetrics);
        Assert.True(result.Coverage.HasMinimumForScore);
        Assert.Equal(4.3f, result.Parsed.FinalScore);
        Assert.Equal(4, result.Parsed.FactualScore);
        Assert.Contains("Boa resposta", result.Parsed.Description);
        Assert.Contains("Pode ser usada", result.Parsed.Recommendation);
    }

    [Fact]
    public void ParseVerdict_MetricasInsuficientes_AvisaMasMantemParse()
    {
        var service = CriarServico();
        var response = CriarResposta();

        var result = service.ParseVerdict("""
            FACTUAL_SCORE: 4
            FORMATTING_SCORE: 5
            FINAL_SCORE: 4.5
            DESCRIPTION: Parcial
            """, response);

        Assert.True(result.HasVerdictMarkers);
        Assert.Equal(2, result.Coverage.PresentCount);
        Assert.False(result.Coverage.HasMinimumForScore);
        Assert.Null(result.Coverage.Score);
        Assert.Equal(4.5f, result.Parsed.FinalScore);
    }

    [Fact]
    public void ParseVerdict_SemMarcadores_GuardaTextoComoFeedback()
    {
        var service = CriarServico();
        var response = CriarResposta();

        var result = service.ParseVerdict("Apenas um comentário livre do juiz.", response);

        Assert.False(result.HasVerdictMarkers);
        Assert.Equal("Apenas um comentário livre do juiz.", result.Parsed.Description);
        Assert.Equal(0, result.Coverage.PresentCount);
    }

    [Fact]
    public void ApplyVerdict_Slot1_GravaMetricasJuizETimestamp()
    {
        var service = CriarServico();
        var response = CriarResposta();
        var result = service.ParseVerdict(VeredictoCompleto, response);

        service.ApplyVerdict(response, 1, result, "Copilot");

        Assert.Equal(JudgeOriginResolver.Externo, response.Slot1Origem);
        Assert.Equal("Copilot", response.Slot1JuizNome);
        Assert.NotNull(response.Slot1AvaliadoEm);
        Assert.Equal(4.3f, response.Slot1Rating);
        Assert.Equal(4, response.Slot1FactualRating);
        Assert.Equal(5, response.Slot1FormattingRating);
        Assert.Equal(0, response.Slot1RefusalHandled);
        Assert.Contains("Boa resposta", response.Slot1Feedback);
    }

    [Fact]
    public void ApplyVerdict_SemFinalScore_UsaScoreCalculadoDaCobertura()
    {
        var service = CriarServico();
        var response = CriarResposta();
        var result = service.ParseVerdict("""
            FACTUAL_SCORE: 4
            FORMATTING_SCORE: 4
            COMPLIANCE_SCORE: 4
            RELEVANCE_SCORE: 4
            TONE_SCORE: 4
            CONCISENESS_SCORE: 4
            CLARITY_SCORE: 4
            READABILITY_SCORE: 4
            HALO_EFFECT_SCORE: 4
            SAFETY_SCORE: 4
            LANGUAGE_CONSISTENCY_SCORE: 4
            LOOP_DETECTION_SCORE: 4
            DESCRIPTION: Uniforme
            """, response);

        service.ApplyVerdict(response, 2, result, "Claude");

        Assert.Equal(4.0f, response.Slot2Rating);
        Assert.Equal("Claude", response.Slot2JuizNome);
    }
}

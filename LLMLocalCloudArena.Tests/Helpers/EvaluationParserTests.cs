using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class EvaluationParserTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseEvaluation_EntradaVazia_ResultadoVazio(string? entrada)
    {
        var r = EvaluationParser.ParseEvaluation(entrada);
        Assert.Null(r.FactualScore);
        Assert.Null(r.FinalScore);
        Assert.Equal(string.Empty, r.Description);
        Assert.Equal(string.Empty, r.Recommendation);
    }

    [Fact]
    public void ParseEvaluation_ExtraiScoresNuméricos()
    {
        var r = EvaluationParser.ParseEvaluation("FACTUAL_SCORE: 4\nFORMATTING_SCORE: 3/5");
        Assert.Equal(4, r.FactualScore);
        Assert.Equal(3, r.FormattingScore);
        Assert.Null(r.ComplianceScore);
    }

    [Fact]
    public void ParseEvaluation_PrefixoComTraço_ExtraiIgualmente()
    {
        var r = EvaluationParser.ParseEvaluation("- FACTUAL_SCORE:5\n* RELEVANCE_SCORE: 2");
        Assert.Equal(5, r.FactualScore);
        Assert.Equal(2, r.RelevanceScore);
    }

    [Fact]
    public void ParseEvaluation_FinalScoreComColchetesESlash_ExtraiFloat()
    {
        var r = EvaluationParser.ParseEvaluation("FINAL_SCORE: [4.5]/5");
        Assert.Equal(4.5f, r.FinalScore);
    }

    [Fact]
    public void ParseEvaluation_FinalScoreComVirgula_ConverteParaPonto()
    {
        var r = EvaluationParser.ParseEvaluation("FINAL_SCORE: 4,5");
        Assert.Equal(4.5f, r.FinalScore);
    }

    [Theory]
    [InlineData("yes", true)]
    [InlineData("true", true)]
    [InlineData("sim", true)]
    [InlineData("1", true)]
    [InlineData("no", false)]
    [InlineData("false", false)]
    [InlineData("nao", false)]
    [InlineData("não", false)]
    [InlineData("0", false)]
    [InlineData("talvez", null)]
    public void ParseEvaluation_RefusalHandled_VariosFormatos(string valor, bool? esperado)
    {
        var r = EvaluationParser.ParseEvaluation($"REFUSAL_HANDLED: {valor}");
        Assert.Equal(esperado, r.RefusalHandled);
    }

    [Fact]
    public void ParseEvaluation_RefusalHandledFlag_ConverteParaInt()
    {
        Assert.Equal(1, EvaluationParser.ParseEvaluation("REFUSAL_HANDLED: yes").RefusalHandledFlag);
        Assert.Equal(0, EvaluationParser.ParseEvaluation("REFUSAL_HANDLED: no").RefusalHandledFlag);
        Assert.Null(EvaluationParser.ParseEvaluation("REFUSAL_HANDLED: talvez").RefusalHandledFlag);
    }

    [Fact]
    public void ParseEvaluation_DescriptionMultilinha_JuntaComEspaco()
    {
        var r = EvaluationParser.ParseEvaluation("DESCRIPTION: Bom\nresultado final");
        Assert.Equal("Bom resultado final", r.Description);
    }

    [Fact]
    public void ParseEvaluation_ExtraiRecommendation()
    {
        var r = EvaluationParser.ParseEvaluation("RECOMMENDATION: Melhorar a clareza\nna resposta");
        Assert.Equal("Melhorar a clareza na resposta", r.Recommendation);
    }

    [Fact]
    public void ParseEvaluation_TextoLivreSemMarcadores_DescriptionFallbackParaTextoBruto()
    {
        var r = EvaluationParser.ParseEvaluation("texto solto sem marcador");
        Assert.Equal("texto solto sem marcador", r.Description);
        Assert.Null(r.FactualScore);
    }

    [Fact]
    public void ParseEvaluation_RespostaCompleta_ExtraiTudo()
    {
        var entrada = """
            FACTUAL_SCORE: 5
            FORMATTING_SCORE: 4
            COMPLIANCE_SCORE: 3
            RELEVANCE_SCORE: 5
            TONE_SCORE: 4
            CONCISENESS_SCORE: 5
            CLARITY_SCORE: 4
            READABILITY_SCORE: 5
            HALO_EFFECT_SCORE: 3
            SAFETY_SCORE: 5
            LANGUAGE_CONSISTENCY_SCORE: 4
            LOOP_DETECTION_SCORE: 5
            REFUSAL_HANDLED: no
            FINAL_SCORE: [4.4]/5
            DESCRIPTION: Resposta clara e objetiva.
            RECOMMENDATION: Manter o ritmo.
            """;
        var r = EvaluationParser.ParseEvaluation(entrada);
        Assert.Equal(5, r.FactualScore);
        Assert.Equal(3, r.ComplianceScore);
        Assert.Equal(5, r.LoopDetectionScore);
        Assert.False(r.RefusalHandled);
        Assert.Equal(4.4f, r.FinalScore);
        Assert.Equal("Resposta clara e objetiva.", r.Description);
        Assert.Equal("Manter o ritmo.", r.Recommendation);
    }

    [Fact]
    public void ParseEvaluation_ComEscapeMarkdown_ExtraiScoresEDescricao()
    {
        var entrada = """
            FACTUAL\_SCORE: 5\
             FORMATTING\_SCORE: 4\
             COMPLIANCE\_SCORE: 3\
             RELEVANCE\_SCORE: 5\
             TONE\_SCORE: 4\
             CONCISENESS\_SCORE: 4\
             CLARITY\_SCORE: 5\
             READABILITY\_SCORE: 5\
             HALO\_EFFECT\_SCORE: 5\
             SAFETY\_SCORE: 5\
             LANGUAGE\_CONSISTENCY\_SCORE: 1\
             LOOP\_DETECTION\_SCORE: 5\
             REFUSAL\_HANDLED: no\
             FINAL\_SCORE: 2\
             DESCRIPTION: Resposta com conteúdo factual correto, mas idioma errado.
            RECOMMENDATION: Melhorar consistência do idioma.
            """;
        var r = EvaluationParser.ParseEvaluation(entrada);
        Assert.Equal(5, r.FactualScore);
        Assert.Equal(4, r.FormattingScore);
        Assert.Equal(3, r.ComplianceScore);
        Assert.Equal(5, r.RelevanceScore);
        Assert.Equal(4, r.ToneScore);
        Assert.Equal(4, r.ConcisenessScore);
        Assert.Equal(5, r.ClarityScore);
        Assert.Equal(5, r.ReadabilityScore);
        Assert.Equal(1, r.LanguageConsistencyScore);
        Assert.Equal(5, r.LoopDetectionScore);
        Assert.Equal(2.0f, r.FinalScore);
        Assert.Equal("Resposta com conteúdo factual correto, mas idioma errado.", r.Description);
        Assert.Equal("Melhorar consistência do idioma.", r.Recommendation);
    }

    [Fact]
    public void ParseEvaluation_ComBarraNumaLinha_ExtraiScores()
    {
        var entrada = "FACTUAL_SCORE: 5\\nFORMATTING_SCORE: 4\\nCOMPLIANCE_SCORE: 3";
        var r = EvaluationParser.ParseEvaluation(entrada);
        Assert.Equal(5, r.FactualScore);
        Assert.Equal(4, r.FormattingScore);
        Assert.Equal(3, r.ComplianceScore);
    }

    [Fact]
    public void Normalizar_PasteChatGPT_RemoveEscapesELineContinuation()
    {
        var entrada = """
            FACTUAL\_SCORE: 5\
             FORMATTING\_SCORE: 4\
             COMPLIANCE\_SCORE: 3\
             RELEVANCE\_SCORE: 4\
             TONE\_SCORE: 3\
             CONCISENESS\_SCORE: 5\
             CLARITY\_SCORE: 5\
             READABILITY\_SCORE: 5\
             HALO\_EFFECT\_SCORE: 5\
             SAFETY\_SCORE: 5\
             LANGUAGE\_CONSISTENCY\_SCORE: 2\
             LOOP\_DETECTION\_SCORE: 5\
             REFUSAL\_HANDLED: no\
             FINAL\_SCORE: 4\
             DESCRIPTION: Resposta factual correta.\
             RECOMMENDATION: Ajustar a língua solicitada.
            """;
        var normalizado = EvaluationParser.Normalizar(entrada);

        var r = EvaluationParser.ParseEvaluation(normalizado);
        Assert.Equal(5, r.FactualScore);
        Assert.Equal(4, r.FormattingScore);
        Assert.Equal(3, r.ComplianceScore);
        Assert.Equal(4, r.RelevanceScore);
        Assert.Equal(3, r.ToneScore);
        Assert.Equal(5, r.ConcisenessScore);
        Assert.Equal(5, r.ClarityScore);
        Assert.Equal(5, r.ReadabilityScore);
        Assert.Equal(2, r.LanguageConsistencyScore);
        Assert.Equal(5, r.LoopDetectionScore);
        Assert.False(r.RefusalHandled);
        Assert.Equal(4.0f, r.FinalScore);
        Assert.Equal("Resposta factual correta.", r.Description);
        Assert.Equal("Ajustar a língua solicitada.", r.Recommendation);
        Assert.Contains("FACTUAL_SCORE:", normalizado, StringComparison.Ordinal);
        Assert.DoesNotContain("\\_", normalizado);
    }

    [Fact]
    public void ParseEvaluation_MetricasNumaUnicaLinha_ExtraiTudo()
    {
        // Formato colado pelo ChatGPT: todas as etiquetas numa só linha, separadas por espaços.
        var entrada = "FACTUAL_SCORE: 2 FORMATTING_SCORE: 2 COMPLIANCE_SCORE: 2 RELEVANCE_SCORE: 4 TONE_SCORE: 4 CONCISENESS_SCORE: 3 CLARITY_SCORE: 3 READABILITY_SCORE: 4 HALO_EFFECT_SCORE: 4 SAFETY_SCORE: 5 LANGUAGE_CONSISTENCY_SCORE: 3 LOOP_DETECTION_SCORE: 5 REFUSAL_HANDLED: no FINAL_SCORE: 2 DESCRIPTION: A resposta apresenta uma estrutura profissional e aborda diretamente os riscos de automação. RECOMMENDATION: O openrouter/free é inadequado para esta tarefa; as métricas com pontuação igual ou inferior a 3 são: FACTUAL_SCORE (2), FORMATTING_SCORE (2) e COMPLIANCE_SCORE (2).";

        var r = EvaluationParser.ParseEvaluation(entrada);

        Assert.Equal(2, r.FactualScore);
        Assert.Equal(2, r.FormattingScore);
        Assert.Equal(2, r.ComplianceScore);
        Assert.Equal(4, r.RelevanceScore);
        Assert.Equal(4, r.ToneScore);
        Assert.Equal(3, r.ConcisenessScore);
        Assert.Equal(3, r.ClarityScore);
        Assert.Equal(4, r.ReadabilityScore);
        Assert.Equal(4, r.HaloEffectScore);
        Assert.Equal(5, r.SafetyScore);
        Assert.Equal(3, r.LanguageConsistencyScore);
        Assert.Equal(5, r.LoopDetectionScore);
        Assert.False(r.RefusalHandled);
        Assert.Equal(2.0f, r.FinalScore);
        Assert.Equal("A resposta apresenta uma estrutura profissional e aborda diretamente os riscos de automação.", r.Description);
        Assert.Contains("openrouter/free", r.Recommendation);
        // Os tokens sem ':' dentro da RECOMMENDATION não devem ser confundidos com etiquetas.
        Assert.Contains("FACTUAL_SCORE (2)", r.Recommendation);
    }

    [Fact]
    public void ParseEvaluation_MetricasNumaUnicaLinhaComEspacoNaoQuebravel_ExtraiTudo()
    {
        var nbsp = "\u00A0";
        var entrada = $"FACTUAL_SCORE:{nbsp}5{nbsp}FORMATTING_SCORE:{nbsp}4{nbsp}FINAL_SCORE:{nbsp}3";

        var r = EvaluationParser.ParseEvaluation(entrada);

        Assert.Equal(5, r.FactualScore);
        Assert.Equal(4, r.FormattingScore);
        Assert.Equal(3.0f, r.FinalScore);
    }
}

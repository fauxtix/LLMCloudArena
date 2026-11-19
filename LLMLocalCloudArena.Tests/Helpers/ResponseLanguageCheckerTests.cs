using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class ResponseLanguageCheckerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Olá")] // poucas palavras
    public void Detect_TextoCurtoOuVazio_RetornaInconclusive(string? texto)
    {
        Assert.Equal(DetectedLanguage.Inconclusive, ResponseLanguageChecker.Detect(texto));
    }

    [Fact]
    public void Detect_TextoPortugues_RetornaPortuguese()
    {
        var texto = "não que de para com uma como mais isso este esta são dos das porque está pode muito também";
        Assert.Equal(DetectedLanguage.Portuguese, ResponseLanguageChecker.Detect(texto));
    }

    [Fact]
    public void Detect_TextoIngles_RetornaEnglish()
    {
        var texto = "the and is of to you with for that this are from your have will can not but they which their there would should about";
        Assert.Equal(DetectedLanguage.English, ResponseLanguageChecker.Detect(texto));
    }

    [Fact]
    public void Detect_EmpateDePontuacao_RetornaInconclusive()
    {
        var texto = "the and is of to you não que de para com uma";
        Assert.Equal(DetectedLanguage.Inconclusive, ResponseLanguageChecker.Detect(texto));
    }

    [Fact]
    public void Detect_IgnoraBlocosDeCodigoEUrls()
    {
        // Texto com bloco de código grande e mistura mínima -> linguagem detetável pelas frases restantes
        var texto = "```php\n" +
                    "the and is of to you with for that this are from your have will can not but they which " +
                    "```\n" +
                    "não que de para com uma como mais isso este esta são dos das porque está pode muito também";
        // As stopwords EN dentro do bloco de código são removidas; restam as PT
        Assert.Equal(DetectedLanguage.Portuguese, ResponseLanguageChecker.Detect(texto));
    }

    [Fact]
    public void ContemMisturaSignificativa_BasePT_ComMuitasPalavrasEN_RetornaTrue()
    {
        var texto = "a resposta portuguesa the the the the the mantém o assunto e conclui de forma natural";
        bool ok = ResponseLanguageChecker.ContemMisturaSignificativa(texto, "pt", out int ocorrencias);
        Assert.True(ok);
        Assert.True(ocorrencias >= 4);
    }

    [Fact]
    public void ContemMisturaSignificativa_TextoVazio_RetornaFalse()
    {
        bool ok = ResponseLanguageChecker.ContemMisturaSignificativa("", "pt", out int ocorrencias);
        Assert.False(ok);
        Assert.Equal(0, ocorrencias);
    }

    [Theory]
    [InlineData(DetectedLanguage.English, "pt", true)]
    [InlineData(DetectedLanguage.Portuguese, "en", true)]
    [InlineData(DetectedLanguage.Portuguese, "pt", false)]
    [InlineData(DetectedLanguage.Inconclusive, "pt", false)]
    [InlineData(DetectedLanguage.English, "xx", true)] // código desconhecido -> esperado PT
    public void IsMismatch_Combinações_RetornaEsperado(DetectedLanguage detetado, string codigo, bool esperado)
    {
        Assert.Equal(esperado, ResponseLanguageChecker.IsMismatch(detetado, codigo));
    }
}

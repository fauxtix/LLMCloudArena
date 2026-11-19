using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class JudgeLanguageGuardTests
{
    [Theory]
    [InlineData("Português (pt-PT)", "pt")]
    [InlineData("English (en-US)", "en")]
    [InlineData("Français (fr-FR)", "fr")]
    public void CodigoEsperado_ExtraiCodigoDoIdiomaDaSessao(string idiomaSessao, string esperado)
    {
        Assert.Equal(esperado, JudgeLanguageGuard.CodigoEsperado(idiomaSessao));
    }

    [Fact]
    public void DeveCapar_RespostaInglesComSessaoPortuguesa_RetornaTrue()
    {
        var texto = "the and is of to you with for that this are from your have will can not but they which their there would should about";
        bool capar = JudgeLanguageGuard.DeveCapar(texto, "Português (pt-PT)", out var detetado);
        Assert.Equal(DetectedLanguage.English, detetado);
        Assert.True(capar);
    }

    [Fact]
    public void DeveCapar_RespostaPortuguesaComSessaoPortuguesa_RetornaFalse()
    {
        var texto = "não que de para com uma como mais isso este esta são dos das porque está pode muito também";
        bool capar = JudgeLanguageGuard.DeveCapar(texto, "Português (pt-PT)", out var detetado);
        Assert.False(capar);
    }

    [Fact]
    public void Capar_SemMaximo_CapaA2()
    {
        Assert.Equal(2, JudgeLanguageGuard.Capar(5));
        Assert.Equal(0, JudgeLanguageGuard.Capar(0));
        Assert.Equal(1, JudgeLanguageGuard.Capar(1));
        Assert.Equal(2, JudgeLanguageGuard.Capar(null));
    }

    [Fact]
    public void Capar_ComMaximoPersonalizado_RespeitaMaximo()
    {
        Assert.Equal(4, JudgeLanguageGuard.Capar(5, 4));
        Assert.Equal(5, JudgeLanguageGuard.Capar(6, 5));
        Assert.Equal(4, JudgeLanguageGuard.Capar(null, 4));
    }

    [Fact]
    public void CaparMistura_CapaA3()
    {
        Assert.Equal(3, JudgeLanguageGuard.CaparMistura(5));
        Assert.Equal(3, JudgeLanguageGuard.CaparMistura(null));
        Assert.Equal(1, JudgeLanguageGuard.CaparMistura(1));
    }
}

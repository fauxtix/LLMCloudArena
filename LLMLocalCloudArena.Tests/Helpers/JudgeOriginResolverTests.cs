using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Services;
using Microsoft.Extensions.Localization;
using Moq;

namespace LLMLocalCloudArena.Tests.Helpers;

public class JudgeOriginResolverTests
{
    [Theory]
    [InlineData(null, null, false)]
    [InlineData(null, 4.0f, true)]
    [InlineData("", 4.0f, true)]
    [InlineData("algum feedback", null, true)]
    [InlineData(" ", null, false)]
    [InlineData("feedback", 4.0f, true)]
    public void TemConteudo_RetornaConformeFeedbackENota(string? feedback, float? nota, bool esperado)
    {
        Assert.Equal(esperado, JudgeOriginResolver.TemConteudo(feedback, nota));
    }

    [Theory]
    [InlineData("gemini")]
    [InlineData("openrouter")]
    [InlineData("externo")]
    public void Normalizar_DadoValorValido_DevolveMesmo(string origem)
    {
        Assert.Equal(origem, JudgeOriginResolver.Normalizar(origem));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("xyz")]
    [InlineData("Gemini")] // case-sensitive
    public void Normalizar_DadoInvalido_DevolveNull(string? origem)
    {
        Assert.Null(JudgeOriginResolver.Normalizar(origem));
    }

    [Theory]
    [InlineData(false, false, null, null)]      // sem conteúdo agora -> null
    [InlineData(true, false, null, "externo")]  // sem origem gravada e sem conteúdo na abertura -> externo
    [InlineData(true, true, null, null)]        // tinha conteúdo na abertura -> null
    [InlineData(true, false, "gemini", "gemini")]
    [InlineData(true, false, "externo", "externo")]
    [InlineData(true, false, "xyz", "externo")] // origem inválida -> externo
    [InlineData(false, false, "gemini", null)]  // sem conteúdo agora, ignora origem
    public void CalcularOrigemSlot_RetornaOrigemEsperada(bool temAgora, bool temAbertura, string? gravada, string? esperado)
    {
        Assert.Equal(esperado, JudgeOriginResolver.CalcularOrigemSlot(temAgora, temAbertura, gravada));
    }

    [Theory]
    [InlineData("gemini", false, false)]  // origem válida -> não é "sem resposta"
    [InlineData(null, false, true)]
    [InlineData(null, true, false)]
    [InlineData("xyz", false, true)]      // origem inválida -> considera sem resposta
    public void SemResposta_RetornaConformeOrigemEConteudo(string? origem, bool temConteudo, bool esperado)
    {
        Assert.Equal(esperado, JudgeLabelResolver.SemResposta(origem, temConteudo));
    }
}

public class JudgeLabelResolverTests
{
    private static IStringLocalizer<SharedResources> LocalizerCriar()
    {
        var mock = new Mock<IStringLocalizer<SharedResources>>();
        mock.Setup(l => l[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, $"[{name}]", false));
        mock.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] _) => new LocalizedString(name, $"[{name}]", false));
        return mock.Object;
    }

    [Fact]
    public void Rotulo_OrigemGemini_DevolveLabelGemini()
    {
        var L = LocalizerCriar();
        var r = JudgeLabelResolver.Rotulo(L, "gemini", true, true);
        Assert.Equal("[Evaluation.JudgeGemini]", r);
    }

    [Fact]
    public void Rotulo_OrigemExternoPrimeiroSlot_DevolveDefaultChatGptGrok()
    {
        var L = LocalizerCriar();
        Assert.Equal(JudgeNameService.DefaultName1, JudgeLabelResolver.Rotulo(L, "externo", true, true));
        Assert.Equal(JudgeNameService.DefaultName2, JudgeLabelResolver.Rotulo(L, "externo", true, false));
    }

    [Fact]
    public void Rotulo_OrigemExternoComNomesConfigurados_DevolveNomes()
    {
        var L = LocalizerCriar();
        Assert.Equal("ChatGPT", JudgeLabelResolver.Rotulo(L, "externo", true, true, "ChatGPT", "Grok"));
        Assert.Equal("Grok", JudgeLabelResolver.Rotulo(L, "externo", true, false, "ChatGPT", "Grok"));
    }

    [Fact]
    public void Rotulo_OrigemExternoComNomeVazio_FazFallbackParaDefault()
    {
        var L = LocalizerCriar();
        Assert.Equal(JudgeNameService.DefaultName1, JudgeLabelResolver.Rotulo(L, "externo", true, true, "  ", "Grok"));
        Assert.Equal(JudgeNameService.DefaultName2, JudgeLabelResolver.Rotulo(L, "externo", true, false, "ChatGPT", null));
    }

    [Fact]
    public void Rotulo_OrigensEmBrancoSemConteudo_DevolveNoResponse()
    {
        var L = LocalizerCriar();
        Assert.Equal("[Evaluation.NoResponse]", JudgeLabelResolver.Rotulo(L, null, false, true));
    }

    [Fact]
    public void Rotulo_SemOrigemComConteudo_DevolveNomeConfiguradoOuDefault()
    {
        var L = LocalizerCriar();
        Assert.Equal(JudgeNameService.DefaultName1, JudgeLabelResolver.Rotulo(L, null, true, true));
        Assert.Equal(JudgeNameService.DefaultName2, JudgeLabelResolver.Rotulo(L, null, true, false));
        Assert.Equal("Copilot", JudgeLabelResolver.Rotulo(L, null, true, true, "Copilot", "Claude"));
        Assert.Equal("Claude", JudgeLabelResolver.Rotulo(L, null, true, false, "Copilot", "Claude"));
    }
}

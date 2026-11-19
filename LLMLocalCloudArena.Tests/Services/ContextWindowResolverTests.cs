using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Services;

public class ContextWindowResolverTests
{
    [Theory]
    [InlineData("gemini-flash-latest")]
    [InlineData("gemini-2.5-flash")]
    [InlineData("gemini-2.5-flash-lite")]
    [InlineData("gemini-3.1-flash-lite")]
    public void GetContextLength_GeminiConhecido_DevolveUmMilhao(string model)
    {
        Assert.Equal(ContextWindowResolver.GeminiDefaultContextLength, ContextWindowResolver.GetContextLength("Gemini", model));
    }

    [Fact]
    public void GetContextLength_GeminiDesconhecido_DevolvePadraoUmMilhao()
    {
        Assert.Equal(ContextWindowResolver.GeminiDefaultContextLength, ContextWindowResolver.GetContextLength("Gemini", "modelo-desconhecido"));
    }

    [Fact]
    public void GetContextLength_GeminiComCatalogo_DevolveValorDoCatalogo()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gemini-2.5-flash-image", 32768 }
        };

        Assert.Equal(32768, ContextWindowResolver.GetContextLength("Gemini", "gemini-2.5-flash-image", catalogo));
    }

    [Fact]
    public void GetContextLength_GeminiCatalogoTemPrecedenciaSobreHardCoded()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gemini-3.8-flash", 500_000 }
        };

        Assert.Equal(500_000, ContextWindowResolver.GetContextLength("Gemini", "gemini-3.8-flash", catalogo));
    }

    [Fact]
    public void GetContextLength_GeminiModeloNovoComCatalogo_NaoUsaHardCoded()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gemini-3.7-flash", 1_048_576 }
        };

        Assert.Equal(1_048_576, ContextWindowResolver.GetContextLength("Gemini", "gemini-3.7-flash", catalogo));
    }

    [Fact]
    public void GetContextLength_GeminiCatalogoSemModelo_UsaHardCoded()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "outro/modelo", 1024 }
        };

        Assert.Equal(1_048_576, ContextWindowResolver.GetContextLength("Gemini", "gemini-3.8-flash", catalogo));
    }

    [Fact]
    public void GetContextLength_GeminiCatalogoComValorInvalido_UsaHardCoded()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gemini-3.8-flash", 0 }
        };

        Assert.Equal(1_048_576, ContextWindowResolver.GetContextLength("Gemini", "gemini-3.8-flash", catalogo));
    }

    [Fact]
    public void GetContextLength_OpenRouterComCatalogo_DevolveValorDoCatalogo()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "deepseek/deepseek-chat", 65536 }
        };

        Assert.Equal(65536, ContextWindowResolver.GetContextLength("OpenRouter", "deepseek/deepseek-chat", catalogo));
    }

    [Fact]
    public void GetContextLength_OpenRouterCatalogoSemModelo_DevolvePadrao()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "outro/modelo", 1024 }
        };

        Assert.Equal(ContextWindowResolver.OpenRouterDefaultContextLength, ContextWindowResolver.GetContextLength("OpenRouter", "openrouter/free", catalogo));
    }

    [Fact]
    public void GetContextLength_OpenRouterSemCatalogo_DevolvePadrao()
    {
        Assert.Equal(ContextWindowResolver.OpenRouterDefaultContextLength, ContextWindowResolver.GetContextLength("OpenRouter", "qualquer/modelo"));
    }

    [Fact]
    public void GetContextLength_ComparacaoDeModeloEIgnoraCaso()
    {
        Assert.Equal(65536, ContextWindowResolver.GetContextLength("openrouter", "DEEPSEEK/deepseek-chat", new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "deepseek/deepseek-chat", 65536 } }));
        Assert.Equal(ContextWindowResolver.GeminiDefaultContextLength, ContextWindowResolver.GetContextLength("gemini", "GEMINI-FLASH-latest"));
    }

    [Fact]
    public void TryGetKnown_OpenRouterComCatalogo_DevolveTrueEValor()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "deepseek/deepseek-chat:free", 65536 }
        };

        Assert.True(ContextWindowResolver.TryGetKnownContextLength("OpenRouter", "deepseek/deepseek-chat:free", catalogo, out var length));
        Assert.Equal(65536, length);
    }

    [Fact]
    public void TryGetKnown_OpenRouterSemEntrada_DevolveFalseEPadrao()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "outro/modelo", 1024 }
        };

        Assert.False(ContextWindowResolver.TryGetKnownContextLength("OpenRouter", "openrouter/free", catalogo, out var length));
        Assert.Equal(ContextWindowResolver.OpenRouterDefaultContextLength, length);
    }

    [Fact]
    public void TryGetKnown_GeminiSempreConhecido_DevolveTrue()
    {
        Assert.True(ContextWindowResolver.TryGetKnownContextLength("Gemini", "qualquer", null, out var length));
        Assert.Equal(ContextWindowResolver.GeminiDefaultContextLength, length);
    }

    [Fact]
    public void TryGetKnown_GeminiComCatalogo_DevolveTrueEValorDoCatalogo()
    {
        var catalogo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "gemini-3.8-flash", 2_000_000 }
        };

        Assert.True(ContextWindowResolver.TryGetKnownContextLength("Gemini", "gemini-3.8-flash", catalogo, out var length));
        Assert.Equal(2_000_000, length);
    }

    [Fact]
    public void OpenRouterDefaultContextLength_ValorPratico_TrintaDoisK()
    {
        Assert.Equal(32_768, ContextWindowResolver.OpenRouterDefaultContextLength);
    }
}
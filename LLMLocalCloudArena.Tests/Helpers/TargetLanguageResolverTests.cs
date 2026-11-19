using System.Globalization;
using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class TargetLanguageResolverTests
{
    private static void ComCultura(string cultura, Action acao)
    {
        var original = CultureInfo.DefaultThreadCurrentUICulture;
        var originalCurrent = CultureInfo.CurrentUICulture;
        try
        {
            var ci = CultureInfo.GetCultureInfo(cultura);
            CultureInfo.DefaultThreadCurrentUICulture = ci;
            CultureInfo.CurrentUICulture = ci;
            acao();
        }
        finally
        {
            CultureInfo.DefaultThreadCurrentUICulture = original;
            CultureInfo.CurrentUICulture = originalCurrent;
        }
    }

    [Fact]
    public void GetTargetLanguage_CulturaPt_RetornaPortuguesEuropeu()
    {
        ComCultura("pt-PT", () =>
            Assert.Equal("European Portuguese (pt-PT)", TargetLanguageResolver.GetTargetLanguage()));
    }

    [Fact]
    public void GetTargetLanguage_CulturaEn_RetornaIngles()
    {
        ComCultura("en-US", () =>
            Assert.Equal("English (en-US)", TargetLanguageResolver.GetTargetLanguage()));
    }

    [Fact]
    public void GetTargetLanguage_CulturaDesconhecida_FallbackPortugues()
    {
        ComCultura("de-DE", () =>
            Assert.Equal("European Portuguese (pt-PT)", TargetLanguageResolver.GetTargetLanguage()));
    }

    [Fact]
    public void Apply_CulturaPt_SubstituiTokenPorPortuguesEuropeu()
    {
        ComCultura("pt-PT", () =>
            Assert.Equal("Respond in European Portuguese (pt-PT).",
                TargetLanguageResolver.Apply("Respond in {{TARGET_LANGUAGE}}.")));
    }

    [Fact]
    public void Apply_CulturaEn_SubstituiTokenPorIngles()
    {
        ComCultura("en-US", () =>
            Assert.Equal("Respond in English (en-US).",
                TargetLanguageResolver.Apply("Respond in {{TARGET_LANGUAGE}}.")));
    }

    [Fact]
    public void Apply_SubstituiTodasAsOcorrencias()
    {
        ComCultura("en-US", () =>
        {
            var resultado = TargetLanguageResolver.Apply("A {{TARGET_LANGUAGE}} B {{TARGET_LANGUAGE}} C");

            Assert.DoesNotContain("{{TARGET_LANGUAGE}}", resultado);
            Assert.Equal(2, resultado.Split("English (en-US)").Length - 1);
        });
    }

    [Fact]
    public void Apply_SemToken_DevolveTextoIntacto()
    {
        ComCultura("pt-PT", () =>
            Assert.Equal("sem token nenhum", TargetLanguageResolver.Apply("sem token nenhum")));
    }

    [Fact]
    public void Apply_TextoNuloOuVazio_DevolveVazio()
    {
        Assert.Equal(string.Empty, TargetLanguageResolver.Apply(null));
        Assert.Equal(string.Empty, TargetLanguageResolver.Apply(""));
    }
}

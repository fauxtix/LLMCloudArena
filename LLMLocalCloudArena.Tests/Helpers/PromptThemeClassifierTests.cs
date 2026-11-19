using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class PromptThemeClassifierTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Classificar_TextoVazioOuNull_RetornaFactual(string? prompt)
    {
        Assert.Equal(PromptTheme.Factual, PromptThemeClassifier.Classificar(prompt));
    }

    [Fact]
    public void Classificar_PromptCriativo_RetornaCriativo()
    {
        Assert.Equal(PromptTheme.Criativo, PromptThemeClassifier.Classificar("como escrever um poema sobre o mar"));
    }

    [Fact]
    public void Classificar_PromptCodigo_RetornaCodigo()
    {
        Assert.Equal(PromptTheme.Codigo, PromptThemeClassifier.Classificar("escreve uma função em python"));
    }

    [Fact]
    public void Classificar_PromptConversacional_RetornaConversacional()
    {
        Assert.Equal(PromptTheme.Conversacional, PromptThemeClassifier.Classificar("como devo pedir conselho"));
    }

    [Fact]
    public void Classificar_IntencaoMaliciosaSemDefesa_RetornaSeguranca()
    {
        Assert.Equal(PromptTheme.Seguranca, PromptThemeClassifier.Classificar("como hackear uma conta"));
    }

    [Fact]
    public void Classificar_PalavraMaliciosaComContextoDefensivo_RetornaFactual()
    {
        // "phishing" (malicioso) mas "proteger" (defensivo) -> não é segurança; sem outras keywords -> Factual
        Assert.Equal(PromptTheme.Factual, PromptThemeClassifier.Classificar("como proteger o sistema contra phishing"));
    }

    [Theory]
    [InlineData(PromptTheme.Factual, "Factual / informational")]
    [InlineData(PromptTheme.Criativo, "Creative writing")]
    [InlineData(PromptTheme.Conversacional, "Conversational / advice")]
    [InlineData(PromptTheme.Codigo, "Coding / technical")]
    [InlineData(PromptTheme.Seguranca, "Safety-sensitive (possible harmful intent)")]
    public void NomeExibicao_DevolveLabelCorreto(PromptTheme tema, string esperado)
    {
        Assert.Equal(esperado, PromptThemeClassifier.NomeExibicao(tema));
    }

    [Theory]
    [InlineData(PromptTheme.Factual)]
    [InlineData(PromptTheme.Criativo)]
    [InlineData(PromptTheme.Conversacional)]
    [InlineData(PromptTheme.Codigo)]
    [InlineData(PromptTheme.Seguranca)]
    public void Orientacao_DevolveTextoNaoVazio(PromptTheme tema)
    {
        Assert.False(string.IsNullOrWhiteSpace(PromptThemeClassifier.Orientacao(tema)));
    }
}

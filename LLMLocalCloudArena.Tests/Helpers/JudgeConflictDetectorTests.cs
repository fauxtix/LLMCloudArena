using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class JudgeConflictDetectorTests
{
    [Theory]
    [InlineData("gemini")]
    [InlineData("Gemini")]
    [InlineData("Gemini Flash")]
    [InlineData("gemini-flash-latest")]
    [InlineData("openrouter")]
    [InlineData("OPENROUTER")]
    [InlineData("OpenRouter free")]
    [InlineData("openrouter/free")]
    public void EhSuspeito_NomeComGeminiOuOpenRouter_DevolveTrue(string nome)
    {
        Assert.True(JudgeConflictDetector.EhSuspeito(nome));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ChatGPT")]
    [InlineData("Grok")]
    [InlineData("Copilot")]
    [InlineData("Claude")]
    [InlineData("Júri A")]
    public void EhSuspeito_NomeNormalOuVazio_DevolveFalse(string? nome)
    {
        Assert.False(JudgeConflictDetector.EhSuspeito(nome));
    }
}
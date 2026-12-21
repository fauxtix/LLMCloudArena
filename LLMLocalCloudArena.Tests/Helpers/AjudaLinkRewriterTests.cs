using LLMLocalCloudArena.Components.Pages;

namespace LLMLocalCloudArena.Tests.Helpers;

public class AjudaLinkRewriterTests
{
    private const string RepoBase = "https://github.com/fauxtix/LLMCloudArena/blob/master/";

    [Fact]
    public void RewriteLinks_FaqRelativeLink_SwitchesToFaqTab()
    {
        var html = "<p><a href=\"./FAQ.md\">FAQ</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains("href=\"/ajuda?tab=faq\"", result);
        Assert.DoesNotContain("./FAQ.md", result);
    }

    [Fact]
    public void RewriteLinks_EnglishFaqLink_SwitchesToFaqTab()
    {
        var html = "<p><a href=\"./FAQ.en.md\">FAQ</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains("href=\"/ajuda?tab=faq\"", result);
    }

    [Fact]
    public void RewriteLinks_GuideLink_SwitchesToGuideTab()
    {
        var html = "<p><a href=\"./Guia_Utilizador.md\">Guia</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains("href=\"/ajuda?tab=guide\"", result);
    }

    [Fact]
    public void RewriteLinks_OtherDocInDocsFolder_PointsToGitHubBlob()
    {
        var html = "<p><a href=\"./CasosDeUso.md\">Casos</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains($"href=\"{RepoBase}LLMLocalCloudArena/Docs/CasosDeUso.md\"", result);
        Assert.Contains("target=\"_blank\"", result);
        Assert.Contains("rel=\"noopener noreferrer\"", result);
    }

    [Fact]
    public void RewriteLinks_RelativePathWithParentSegments_ResolvesAtRepoRoot()
    {
        var html = "<p><a href=\"../../README.md\">README</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains($"href=\"{RepoBase}README.md\"", result);
    }

    [Fact]
    public void RewriteLinks_RelativeLinkWithAnchor_PreservesAnchor()
    {
        var html = "<p><a href=\"./Glossario.md#slot\">Slot</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains($"href=\"{RepoBase}LLMLocalCloudArena/Docs/Glossario.md#slot\"", result);
    }

    [Fact]
    public void RewriteLinks_ExternalLink_OpensInNewTab()
    {
        var html = "<p><a href=\"https://dotnet.microsoft.com/download\">.NET</a></p>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Contains("href=\"https://dotnet.microsoft.com/download\" target=\"_blank\"", result);
    }

    [Fact]
    public void RewriteLinks_AnchorAndAppAbsoluteLinks_AreUnchanged()
    {
        var html = "<a href=\"#seccao\">A</a><a href=\"/chat\">B</a>";

        var result = Ajuda.RewriteLinks(html);

        Assert.Equal(html, result);
    }

    [Theory]
    [InlineData("LLMLocalCloudArena/Docs/../../README.md", "README.md")]
    [InlineData("LLMLocalCloudArena/Docs/./FAQ.md", "LLMLocalCloudArena/Docs/FAQ.md")]
    [InlineData("a/b/../c.md", "a/c.md")]
    public void NormalizeRepoPath_ResolvesSegments(string input, string expected)
    {
        Assert.Equal(expected, Ajuda.NormalizeRepoPath(input));
    }
}

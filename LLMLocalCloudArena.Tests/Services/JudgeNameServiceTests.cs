using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using Moq;

namespace LLMLocalCloudArena.Tests.Services;

public class JudgeNameServiceTests
{
    private static JudgeNameService CriarServico(Dictionary<string, string> valores)
    {
        var repo = new Mock<ISettingsRepository>();
        repo.Setup(r => r.GetValueAsync(It.IsAny<string>()))
            .Returns((string chave) => Task.FromResult<string?>(valores.GetValueOrDefault(chave)));
        return new JudgeNameService(repo.Object);
    }

    [Fact]
    public async Task GetName1_SemConfiguracao_DevolveDefaultChatGpt()
    {
        var servico = CriarServico(new Dictionary<string, string>());
        Assert.Equal(JudgeNameService.DefaultName1, await servico.GetName1Async());
    }

    [Fact]
    public async Task GetName2_SemConfiguracao_DevolveDefaultGrok()
    {
        var servico = CriarServico(new Dictionary<string, string>());
        Assert.Equal(JudgeNameService.DefaultName2, await servico.GetName2Async());
    }

    [Fact]
    public async Task GetName1_ComConfiguracao_DevolveNomeGravado()
    {
        var servico = CriarServico(new Dictionary<string, string> { ["Judge:Name1"] = "Copilot" });
        Assert.Equal("Copilot", await servico.GetName1Async());
    }

    [Fact]
    public async Task GetName2_ComConfiguracao_DevolveNomeGravado()
    {
        var servico = CriarServico(new Dictionary<string, string> { ["Judge:Name2"] = "Grok" });
        Assert.Equal("Grok", await servico.GetName2Async());
    }

    [Fact]
    public async Task GetName1_ValorEmBranco_DevolveDefaultChatGpt()
    {
        var servico = CriarServico(new Dictionary<string, string> { ["Judge:Name1"] = "   " });
        Assert.Equal(JudgeNameService.DefaultName1, await servico.GetName1Async());
    }
}
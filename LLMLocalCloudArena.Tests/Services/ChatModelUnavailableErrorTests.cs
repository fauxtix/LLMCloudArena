using LLMLocalCloudArena.Components.Pages;

namespace LLMLocalCloudArena.Tests.Services;

/// <summary>
/// Regras que decidem se a varredura de modelos salta para o candidato seguinte
/// (<c>Chat.SendMessage</c>) ou se aborta com alerta ao utilizador.
/// </summary>
public class ChatModelUnavailableErrorTests
{
    [Fact]
    public void GeminiModeloRemovido_EIndisponivel()
    {
        var ex = new InvalidOperationException("Gemini: modelo 'gemini-2.5-flash-lite' não encontrado ou URL incorreta.");

        Assert.True(Chat.IsModelUnavailableError(ex));
    }

    [Fact]
    public void OpenRouterModeloRestrito_EIndisponivel()
    {
        Assert.True(Chat.IsModelUnavailableError(new InvalidOperationException("only available on agentic harnesses")));
        Assert.True(Chat.IsModelUnavailableError(new InvalidOperationException("available only for coding agent use")));
    }

    [Fact]
    public void GeminiChaveInvalida_NaoEIndisponibilidadeDeModelo()
    {
        var ex = new InvalidOperationException("Gemini: chave de API inválida ou sem permissões.");

        Assert.False(Chat.IsModelUnavailableError(ex));
    }

    [Fact]
    public void ErrosTransitorios_NaoSaoIndisponibilidadeDeModelo()
    {
        Assert.False(Chat.IsModelUnavailableError(new InvalidOperationException("Gemini está temporariamente indisponível (503). Tente novamente mais tarde.")));
        Assert.False(Chat.IsModelUnavailableError(new InvalidOperationException("Gemini: limite de requisições excedido (429). Aguarde alguns minutos e tente novamente.")));
        Assert.False(Chat.IsModelUnavailableError(new InvalidOperationException("Erro de rede ao comunicar com Gemini: timeout")));
    }

    [Fact]
    public void ErroDeRedeOpenRouter_NaoEIndisponibilidadeDeModelo()
    {
        Assert.False(Chat.IsModelUnavailableError(new InvalidOperationException("Erro de rede ao comunicar com OpenRouter: connection reset")));
    }
}

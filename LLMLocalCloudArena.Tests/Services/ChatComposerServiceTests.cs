using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services;

namespace LLMLocalCloudArena.Tests.Services;

public class ChatComposerServiceTests
{
    private static ChatMessage Msg(bool isUser, string text, bool isSystem = false) => new()
    {
        Text = text,
        IsCurrentUser = isUser,
        IsSystem = isSystem
    };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Prepare_PromptVazio_RetornaNull(string? prompt)
    {
        var svc = new ChatComposerService();
        var mensagens = new List<ChatMessage> { Msg(true, "olá") };
        Assert.Null(svc.Prepare(mensagens, prompt, "", "welcome", "model", "provider"));
    }

    [Fact]
    public void Prepare_HistoricoVazio_RetornaNull()
    {
        var svc = new ChatComposerService();
        var mensagens = new List<ChatMessage>();
        Assert.Null(svc.Prepare(mensagens, "olá", "", "welcome", "model", "provider"));
    }

    [Fact]
    public void Prepare_HistoricoNaoTerminaEmUser_RetornaNull()
    {
        var svc = new ChatComposerService();
        var mensagens = new List<ChatMessage> { Msg(false, "resposta do assistente") };
        Assert.Null(svc.Prepare(mensagens, "outra pergunta", "", "welcome", "model", "provider"));
    }

    [Fact]
    public void Prepare_HistoricoValido_ConstroiPayloadComModeloEProvider()
    {
        var svc = new ChatComposerService();
        var mensagens = new List<ChatMessage> { Msg(true, "pergunta do utilizador") };
        var resultado = svc.Prepare(mensagens, "pergunta do utilizador", "instrução do sistema", "welcome", "meu-modelo", "Gemini");

        Assert.NotNull(resultado);
        Assert.Equal("meu-modelo", resultado.Payload.Model);
        Assert.Equal("Gemini", resultado.Payload.Provider);
        Assert.Equal("Gemini", resultado.Provider);
        Assert.Equal(4096, resultado.Payload.MaxTokens);
        Assert.True(resultado.Payload.Stream);
        Assert.False(resultado.Payload.EnableReasoning);
        Assert.Equal("user", resultado.Payload.Messages[^1].Role);
        Assert.InRange(resultado.Temperature, 0.10, 0.90);
    }

    [Fact]
    public void Prepare_EnableReasoningTrue_PropagaParaPayload()
    {
        var svc = new ChatComposerService();
        var mensagens = new List<ChatMessage> { Msg(true, "pergunta") };
        var resultado = svc.Prepare(mensagens, "pergunta", "", "welcome", "meu-modelo", "OpenRouter", enableReasoning: true);

        Assert.NotNull(resultado);
        Assert.True(resultado.Payload.EnableReasoning);
    }

    [Fact]
    public void BuildHistory_IncluiSystemEOrdenaRoles()
    {
        var mensagens = new List<ChatMessage>
        {
            Msg(false, "resposta antiga"),
            Msg(true, "pergunta nova", isSystem: false)
        };
        var historia = ChatComposerService.BuildHistory(mensagens, "system prep", "welcome");

        Assert.Equal(3, historia.Count);
        Assert.Equal("system", historia[0].Role);
        Assert.Equal("assistant", historia[1].Role);
        Assert.Equal("user", historia[2].Role);
    }

    [Fact]
    public void BuildHistory_OmiteWelcomeETresPontoEAssistente()
    {
        var mensagens = new List<ChatMessage>
        {
            Msg(false, "welcome"),       // igual ao welcome -> omitido
            Msg(false, "..."),           // marcador -> omitido
            Msg(false, "resposta real")  // incluído
        };
        var historia = ChatComposerService.BuildHistory(mensagens, "", "welcome");

        Assert.Single(historia);
        Assert.Equal("assistant", historia[0].Role);
        Assert.Equal("resposta real", historia[0].Content);
    }

    [Fact]
    public void BuildHistory_ComJanelaPequena_TruncaMensagensAntigas()
    {
        var mensagens = new List<ChatMessage>();
        for (int i = 0; i < 10; i++)
        {
            mensagens.Add(Msg(true, $"Pergunta {i} {new string('x', 200)}"));
            mensagens.Add(Msg(false, $"Resposta {i} {new string('y', 400)}"));
        }
        mensagens.Add(Msg(true, "Pergunta final"));

        var historia = ChatComposerService.BuildHistory(mensagens, "", "welcome", contextLength: 2048);

        Assert.Contains(historia, m => m.Role == "user" && m.Content == "Pergunta final");
        Assert.Equal("user", historia[^1].Role);
        Assert.True(historia.Count < 21, $"História deveria ser truncada, mas tem {historia.Count} mensagens.");
    }

    [Fact]
    public void BuildHistory_JanelaPequenaETerminaEmAssistant_NaoDevolveHistoricoOriginal()
    {
        var mensagens = new List<ChatMessage>
        {
            Msg(true, new string('a', 400)),
            Msg(false, new string('b', 400)),
            Msg(true, new string('c', 400)),
            Msg(false, "resposta final")
        };

        var historia = ChatComposerService.BuildHistory(mensagens, "", "welcome", contextLength: 100);

        Assert.Single(historia);
        Assert.Equal("resposta final", historia[0].Content);
        Assert.Equal("assistant", historia[0].Role);
    }

    [Fact]
    public void BuildHistory_ComJanelaSuficiente_NaoTrunca()
    {
        var mensagens = new List<ChatMessage>
        {
            Msg(true, "pergunta"),
            Msg(false, "resposta")
        };

        var historia = ChatComposerService.BuildHistory(mensagens, "", "welcome", contextLength: 100_000);

        Assert.Equal(2, historia.Count);
        Assert.Equal("user", historia[0].Role);
        Assert.Equal("assistant", historia[1].Role);
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("abcd", 1)]     // 4/4 = 1
    [InlineData("abcde", 2)]    // 5/4 = 1.25 -> ceil 2
    [InlineData("12345678", 2)] // 8/4 = 2
    public void EstimateTokens_CalculaEstimativa(string texto, int esperado)
    {
        Assert.Equal(esperado, ChatComposerService.EstimateTokens(texto));
    }

    [Fact]
    public void ExtractSummaryFromResponse_ExtraiResumoECorpo()
    {
        var (sumario, corpo) = ChatComposerService.ExtractSummaryFromResponse("SUMMARY: Resumo gerado\ncorpo do texto");
        Assert.Equal("Resumo gerado", sumario);
        Assert.Equal("corpo do texto", corpo);
    }

    [Fact]
    public void ExtractSummaryFromResponse_SemMarcador_DevolveNullETexto()
    {
        var (sumario, corpo) = ChatComposerService.ExtractSummaryFromResponse("apenas texto normal");
        Assert.Null(sumario);
        Assert.Equal("apenas texto normal", corpo);
    }

    [Fact]
    public void ExtractSummaryFromResponse_ComSeparador_DevolveNullETexto()
    {
        var resposta = "SUMMARY: Resumo\n---\ncorpo";
        var (sumario, corpo) = ChatComposerService.ExtractSummaryFromResponse(resposta);
        Assert.Null(sumario);
        Assert.Equal(resposta, corpo);
    }

    [Theory]
    [InlineData("O que é ASP NET Core?")]
    [InlineData("Explica o conceito de abstração")]
    public void SmartFallbackDescription_FraseCurta_DevolveInteira(string prompt)
    {
        string desc = ChatComposerService.SmartFallbackDescription(prompt);
        Assert.Equal(prompt, desc);
    }
}

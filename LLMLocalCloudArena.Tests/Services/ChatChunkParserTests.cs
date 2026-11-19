using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Services;

public class ChatChunkParserTests
{
    [Fact]
    public void ParseOpenRouterChunk_ComApenasTexto_DevolveTexto()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"content\":\"Olá\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("Olá", chunk.Text);
        Assert.Null(chunk.PromptTokens);
        Assert.Null(chunk.CompletionTokens);
        Assert.Null(chunk.TotalTokens);
    }

    [Fact]
    public void ParseOpenRouterChunk_ComUsage_SemTexto_DevolveContagens()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[],\"usage\":{\"prompt_tokens\":12,\"completion_tokens\":34,\"total_tokens\":46}}");

        Assert.NotNull(chunk);
        Assert.Equal(string.Empty, chunk.Text);
        Assert.Equal(12, chunk.PromptTokens);
        Assert.Equal(34, chunk.CompletionTokens);
        Assert.Equal(46, chunk.TotalTokens);
    }

    [Fact]
    public void ParseOpenRouterChunk_ComTextoEUsage_DevolveAmbos()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"content\":\"nova\"}}],\"usage\":{\"prompt_tokens\":5,\"completion_tokens\":6,\"total_tokens\":11}}");

        Assert.NotNull(chunk);
        Assert.Equal("nova", chunk.Text);
        Assert.Equal(5, chunk.PromptTokens);
        Assert.Equal(6, chunk.CompletionTokens);
        Assert.Equal(11, chunk.TotalTokens);
    }

    [Fact]
    public void ParseOpenRouterChunk_UsageNaoNumerico_IgnoraContagens()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"content\":\"x\"}}],\"usage\":{\"prompt_tokens\":\"n/a\"}}");

        Assert.NotNull(chunk);
        Assert.Equal("x", chunk.Text);
        Assert.Null(chunk.PromptTokens);
    }

    [Fact]
    public void ParseOpenRouterChunk_SemTextoNemUsage_DevolveNull()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{},\"finish_reason\":null}]}");

        Assert.Null(chunk);
    }

    [Fact]
    public void ParseOpenRouterChunk_ComModelo_DevolveIdDoModelo()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"id\":\"gen-1\",\"model\":\"deepseek/deepseek-chat\",\"choices\":[{\"delta\":{\"content\":\"Olá\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("deepseek/deepseek-chat", chunk.Model);
        Assert.Equal("Olá", chunk.Text);
    }

    [Fact]
    public void ParseOpenRouterChunk_SoModeloComContentVazio_DevolveModelo()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"model\":\"qwen/qwen-2.5\",\"choices\":[{\"delta\":{\"role\":\"assistant\",\"content\":\"\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("qwen/qwen-2.5", chunk.Model);
        Assert.Equal(string.Empty, chunk.Text);
    }

    [Fact]
    public void ParseOpenRouterChunk_ComReasoning_DevolveTextoEReasoning()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"content\":\"resposta\",\"reasoning\":\"pensando passo a passo\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("resposta", chunk.Text);
        Assert.Equal("pensando passo a passo", chunk.Reasoning);
    }

    [Fact]
    public void ParseOpenRouterChunk_ComReasoningContent_DevolveReasoning()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"reasoning_content\":\"raciocínio do deepseek\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal(string.Empty, chunk.Text);
        Assert.Equal("raciocínio do deepseek", chunk.Reasoning);
    }

    [Fact]
    public void ParseOpenRouterChunk_SoReasoning_DevolveChunkComReasoning()
    {
        var chunk = ChatChunkParser.ParseOpenRouterChunk(
            "{\"choices\":[{\"delta\":{\"reasoning\":\"vou analisar o problema\"}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("vou analisar o problema", chunk.Reasoning);
        Assert.Equal(string.Empty, chunk.Text);
    }

    [Fact]
    public void ParseOpenRouterChunk_JsonInvalido_DevolveNull()
    {
        Assert.Null(ChatChunkParser.ParseOpenRouterChunk("isto não é json"));
    }

    [Fact]
    public void ParseGeminiChunk_ComApenasTexto_DevolveTexto()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Olá mundo\"}]}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("Olá mundo", chunk.Text);
        Assert.Null(chunk.PromptTokens);
        Assert.Null(chunk.CompletionTokens);
        Assert.Null(chunk.TotalTokens);
    }

    [Fact]
    public void ParseGeminiChunk_ComUsageMetadata_DevolveContagens()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[],\"usageMetadata\":{\"promptTokenCount\":7,\"candidatesTokenCount\":8,\"totalTokenCount\":15}}");

        Assert.NotNull(chunk);
        Assert.Equal(string.Empty, chunk.Text);
        Assert.Equal(7, chunk.PromptTokens);
        Assert.Equal(8, chunk.CompletionTokens);
        Assert.Equal(15, chunk.TotalTokens);
    }

    [Fact]
    public void ParseGeminiChunk_ComTextoEUsage_DevolveAmbos()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"fim\"}]}}],\"usageMetadata\":{\"promptTokenCount\":3,\"candidatesTokenCount\":4,\"totalTokenCount\":7}}");

        Assert.NotNull(chunk);
        Assert.Equal("fim", chunk.Text);
        Assert.Equal(3, chunk.PromptTokens);
        Assert.Equal(4, chunk.CompletionTokens);
        Assert.Equal(7, chunk.TotalTokens);
    }

    [Fact]
    public void ParseGeminiChunk_SemTextoNemUsage_DevolveNull()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"finishReason\":\"STOP\"}]}");

        Assert.Null(chunk);
    }

    [Fact]
    public void ParseGeminiChunk_JsonInvalido_DevolveNull()
    {
        Assert.Null(ChatChunkParser.ParseGeminiChunk("não-json"));
    }

    [Fact]
    public void ParseGeminiChunk_ComPartThought_DevolveReasoning()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"a pensar internamente\",\"thought\":true}]}}]}");

        Assert.NotNull(chunk);
        Assert.Equal(string.Empty, chunk.Text);
        Assert.Equal("a pensar internamente", chunk.Reasoning);
    }

    [Fact]
    public void ParseGeminiChunk_ComPartThoughtETexto_DevolveTextoEReasoning()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"primeiro raciocínio\",\"thought\":true},{\"text\":\"segundo raciocínio\",\"thought\":true},{\"text\":\"resposta final\"}]}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("resposta final", chunk.Text);
        Assert.Equal("primeiro raciocíniosegundo raciocínio", chunk.Reasoning);
    }

    [Fact]
    public void ParseGeminiChunk_SoThoughtSemUsage_DevolveChunkComReasoning()
    {
        var chunk = ChatChunkParser.ParseGeminiChunk(
            "{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"vou verificar\",\"thought\":true}]}}]}");

        Assert.NotNull(chunk);
        Assert.Equal("vou verificar", chunk.Reasoning);
        Assert.Equal(string.Empty, chunk.Text);
    }
}
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Services;

public class CloudRequestBodyBuilderTests
{
    private static CloudChatPayload Payload(bool enableReasoning) => new()
    {
        Provider = "OpenRouter",
        Model = "meta-llama/llama-3.3-70b-instruct",
        Messages = new List<CloudChatMessage> { new() { Role = "user", Content = "olá" } },
        Temperature = 0.3,
        MaxTokens = 2048,
        EnableReasoning = enableReasoning
    };

    [Fact]
    public void BuildOpenRouterBody_ReasoningDesligado_OmitReasoning()
    {
        var body = CloudRequestBodyBuilder.BuildOpenRouterBody(Payload(enableReasoning: false));
        var json = System.Text.Json.JsonSerializer.Serialize(body);

        Assert.DoesNotContain("reasoning", json);
        Assert.Contains("stream_options", json);
        Assert.Contains("include_usage", json);
        Assert.Contains("meta-llama/llama-3.3-70b-instruct", json);
    }

    [Fact]
    public void BuildOpenRouterBody_ReasoningLigado_IncluiReasoningEnabled()
    {
        var body = CloudRequestBodyBuilder.BuildOpenRouterBody(Payload(enableReasoning: true));
        var json = System.Text.Json.JsonSerializer.Serialize(body);

        Assert.Contains("\"reasoning\":{\"enabled\":true}", json);
    }

    [Fact]
    public void BuildGeminiGenerationConfig_ReasoningDesligado_OmitThinkingConfig()
    {
        var config = CloudRequestBodyBuilder.BuildGeminiGenerationConfig(Payload(enableReasoning: false));
        var json = System.Text.Json.JsonSerializer.Serialize(config);

        Assert.DoesNotContain("thinkingConfig", json);
        Assert.Contains("maxOutputTokens", json);
    }

    [Fact]
    public void BuildGeminiGenerationConfig_ReasoningLigado_IncluiThinkingBudget()
    {
        var config = CloudRequestBodyBuilder.BuildGeminiGenerationConfig(Payload(enableReasoning: true));
        var json = System.Text.Json.JsonSerializer.Serialize(config);

        Assert.Contains("\"thinkingConfig\":{\"thinkingBudget\":1024}", json);
    }

    [Fact]
    public void BuildOpenRouterBody_MaxTokensNulo_UsaDefault()
    {
        var payload = Payload(enableReasoning: false);
        payload.MaxTokens = null;

        var body = CloudRequestBodyBuilder.BuildOpenRouterBody(payload);
        var json = System.Text.Json.JsonSerializer.Serialize(body);

        Assert.Contains($"\"max_tokens\":{CloudChatPayload.DefaultMaxTokens}", json);
    }

    [Fact]
    public void BuildGeminiGenerationConfig_MaxTokensNulo_UsaDefault()
    {
        var payload = Payload(enableReasoning: false);
        payload.MaxTokens = null;

        var config = CloudRequestBodyBuilder.BuildGeminiGenerationConfig(payload);
        var json = System.Text.Json.JsonSerializer.Serialize(config);

        Assert.Contains($"\"maxOutputTokens\":{CloudChatPayload.DefaultMaxTokens}", json);
    }
}
using LLMLocalCloudArena.Models.DTO;

namespace LLMLocalCloudArena.Services.Helpers;

/// <summary>
/// Constrói os requests bodies dos providers, condicionando os parâmetros de
/// reasoning (OpenRouter: reasoning; Gemini: thinkingConfig) à opção EnableReasoning.
/// Omitir estes campos quando desligados evita erros 400 em modelos que não os suportam.
/// </summary>
public static class CloudRequestBodyBuilder
{
    public static Dictionary<string, object> BuildOpenRouterBody(CloudChatPayload payload)
    {
        var body = new Dictionary<string, object>
        {
            ["model"] = payload.Model,
            ["messages"] = payload.Messages
                .Select(m => new { role = m.Role, content = m.Content })
                .ToArray(),
            ["stream"] = true,
            ["stream_options"] = new { include_usage = true },
            ["temperature"] = payload.Temperature,
            ["max_tokens"] = payload.MaxTokens ?? CloudChatPayload.DefaultMaxTokens
        };

        if (payload.EnableReasoning)
        {
            body["reasoning"] = new { enabled = true };
        }

        return body;
    }

    public static Dictionary<string, object> BuildGeminiGenerationConfig(CloudChatPayload payload)
    {
        var config = new Dictionary<string, object>
        {
            ["temperature"] = payload.Temperature,
            ["maxOutputTokens"] = payload.MaxTokens ?? CloudChatPayload.DefaultMaxTokens
        };

        if (payload.EnableReasoning)
        {
            config["thinkingConfig"] = new { thinkingBudget = 1024 };
        }

        return config;
    }
}
using LLMLocalCloudArena.Services.Implementations.Services;

namespace LLMLocalCloudArena.Tests.Helpers;

public class OpenRouterCatalogFilterTests
{
    [Theory]
    [InlineData("google/gemma-4-31b-it:free", true)]
    [InlineData("google/gemma-4-26b-a4b-it:free", true)]
    [InlineData("nvidia/nemotron-3-ultra-550b-a55b:free", true)]
    [InlineData("nvidia/nemotron-3.5-lightning:free", true)]
    [InlineData("nvidia/nemotron-3-nano-omni-30b-a3b-reasoning:free", true)]
    [InlineData("z-ai/glm-5.3:free", true)]
    public void EhModeloChatValido_ModelosAprovados_DevolveTrue(string modelId, bool esperado)
    {
        Assert.Equal(esperado, OpenRouterCatalogService.EhModeloChatValido(modelId));
    }

    [Theory]
    [InlineData("openrouter/free")]
    [InlineData("nvidia/nemotron-3-super-120b-a12b:free")]
    [InlineData("minimax/minimax-m3:free")]
    [InlineData("minimax/minimax-m2.7:free")]
    [InlineData("z-ai/glm-5.2:free")]
    [InlineData("nvidia/nemotron-3.5-content-safety:free")]
    [InlineData("google/lyria-3-pro-preview")]
    [InlineData("google/lyria-3-clip-preview")]
    [InlineData("thinkingmachines/inkling:free")]
    [InlineData("thinkingmachines/inkling-small:free")]
    [InlineData("poolside/laguna-s-2.1:free")]
    [InlineData("poolside/laguna-xs-2.1:free")]
    [InlineData("cohere/north-mini-code:free")]
    [InlineData("liquid/lfm-2.5-2.6b:free")]
    [InlineData("dots-studio/dots-3-note-preview:free")]
    [InlineData("some-embed-model:free")]
    [InlineData("a-reranker-model:free")]
    public void EhModeloChatValido_ModelosNaoAprovados_DevolveFalse(string modelId)
    {
        Assert.False(OpenRouterCatalogService.EhModeloChatValido(modelId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EhModeloChatValido_NuloOuVazio_DevolveFalse(string? modelId)
    {
        Assert.False(OpenRouterCatalogService.EhModeloChatValido(modelId));
    }

    [Theory]
    [InlineData("novo-modelo-desconhecido:free")]
    [InlineData("qualquer-coisa:free")]
    public void EhModeloChatValido_ModelosNovosNaoAprovados_DevolveFalse(string modelId)
    {
        Assert.False(OpenRouterCatalogService.EhModeloChatValido(modelId));
    }
}

using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class ModeloResolvidoResolverTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" ", null)]
    public void Resolver_SemRealModel_DevolveNull(string? nomeModelo, string? realServedModel)
    {
        Assert.Null(ModeloResolvidoResolver.Resolver(nomeModelo, realServedModel));
    }

    [Fact]
    public void Resolver_ModeloIgual_DevolveNull()
    {
        Assert.Null(ModeloResolvidoResolver.Resolver("gemini-flash-latest", "gemini-flash-latest"));
    }

    [Fact]
    public void Resolver_ModeloIgualCasoInsensitive_DevolveNull()
    {
        Assert.Null(ModeloResolvidoResolver.Resolver("OpenRouter/Free", "openrouter/free"));
    }

    [Fact]
    public void Resolver_RouterAutomatico_DevolveModeloReal()
    {
        // OpenRouter automático → router escolhe um modelo concreto
        Assert.Equal("nvidia/llama-3.1-nemotron-ultra-253b:free",
            ModeloResolvidoResolver.Resolver("openrouter/free", "nvidia/llama-3.1-nemotron-ultra-253b:free"));
    }

    [Fact]
    public void Resolver_FallbackGemini_DevolveModeloFallback()
    {
        // Gemini: base = gemini-flash-latest, fallback = gemini-3.1-flash-lite
        Assert.Equal("gemini-3.1-flash-lite",
            ModeloResolvidoResolver.Resolver("gemini-flash-latest", "gemini-3.1-flash-lite"));
    }

    [Fact]
    public void Resolver_FallbackOpenRouter_DevolveModeloResolvido()
    {
        // Modelo específico 404→free
        Assert.Equal("google/gemma-3n-e4b-it:free",
            ModeloResolvidoResolver.Resolver("mistralai/mistral-small-3.2", "google/gemma-3n-e4b-it:free"));
    }

    [Fact]
    public void Resolver_ModeloEspecificoSemFallback_DevolveNull()
    {
        // Modelo específico usado diretamente
        Assert.Null(ModeloResolvidoResolver.Resolver("meta-llama/llama-4-maverick:free", "meta-llama/llama-4-maverick:free"));
    }
}

using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class TrainingYearResolverTests
{
    [Fact]
    public void Resolve_ModeloResolvidoTemPrioridadeSobreONomePedido()
    {
        string year = TrainingYearResolver.Resolve(
            "openrouter/free",
            "gemini-2.5-flash",
            Array.Empty<OpenRouterCatalogModel>(),
            Array.Empty<GeminiCatalogModel>());

        Assert.Equal("2025", year);
    }

    [Fact]
    public void Resolve_ModeloOpenRouterConhecido_UsaCatalogo()
    {
        var models = new List<OpenRouterCatalogModel>
        {
            new() { Id = "nvidia/nemotron-3.5-lightning:free", Nome = "Nemotron" }
        };

        string year = TrainingYearResolver.Resolve(
            "nvidia/nemotron-3.5-lightning:free",
            null,
            models,
            Array.Empty<GeminiCatalogModel>());

        Assert.Equal("2025", year);
    }

    [Theory]
    [InlineData("gemini-1.5-flash", "2023")]
    [InlineData("gemini-2.0-flash", "2024")]
    [InlineData("gemini-2.5-flash", "2025")]
    [InlineData("gemini-3.8-flash", "2025")]
    [InlineData("gemma-4-31b-it", "2025")]
    public void ResolveHeuristic_FamiliasConhecidas_DevolveAnoEsperado(string model, string expected)
    {
        Assert.Equal(expected, TrainingYearResolver.ResolveHeuristic(model));
    }

    [Fact]
    public void Resolve_ModeloDesconhecido_DevolveDefaultConservador()
    {
        Assert.Equal(
            TrainingYearResolver.DefaultYear,
            TrainingYearResolver.ResolveHeuristic("modelo-totalmente-desconhecido"));
    }

    [Fact]
    public void Resolve_GeminiSemHeuristica_UsaAnoDeLancamentoComoFallback()
    {
        var gemini = new List<GeminiCatalogModel>
        {
            new() { Id = "gemini-experimental", ReleaseDate = new DateTime(2026, 1, 1) }
        };

        string year = TrainingYearResolver.Resolve(
            "gemini-experimental",
            null,
            Array.Empty<OpenRouterCatalogModel>(),
            gemini);

        Assert.Equal("2026", year);
    }

    [Fact]
    public void Resolve_NomeVazio_DevolveDefault()
    {
        Assert.Equal(
            TrainingYearResolver.DefaultYear,
            TrainingYearResolver.Resolve(null, null, null, null));
    }
}

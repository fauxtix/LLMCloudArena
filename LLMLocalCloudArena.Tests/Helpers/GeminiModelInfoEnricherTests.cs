using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class GeminiModelInfoEnricherTests
{
    [Fact]
    public void Enriquecer_ModeloComCorrespondencia_PreencheDadosDoOpenRouter()
    {
        var gemini = new List<GeminiCatalogModel>
        {
            new() { Id = "gemini-3.8-flash", DisplayName = "Gemini 3.8 Flash", Version = "3.0", ContextLength = 1048576, SuportaGenerateContent = true }
        };
        var catalogoOpenRouter = new List<OpenRouterCatalogModel>
        {
            new()
            {
                Id = "google/gemini-3.8-flash",
                Descricao = "Descrição vinda do OpenRouter.",
                ReleaseDate = new DateTime(2026, 9, 2),
                IntelligenceIndex = 40.9,
                CodingIndex = 76.3,
                AgenticIndex = 40.2
            },
            // Variante ":batch" com o mesmo nome base — não deve ser usada.
            new() { Id = "google/gemini-3.8-flash:batch", Descricao = "não usar" }
        };

        var resultado = GeminiModelInfoEnricher.Enriquecer(gemini, catalogoOpenRouter);

        var modelo = Assert.Single(resultado);
        // Campos originais preservados (a cópia não pode perder campos do DTO).
        Assert.Equal("gemini-3.8-flash", modelo.Id);
        Assert.Equal("Gemini 3.8 Flash", modelo.DisplayName);
        Assert.Equal("3.0", modelo.Version);
        Assert.Equal(1048576, modelo.ContextLength);
        Assert.True(modelo.SuportaGenerateContent);
        // Dados extra vindos do OpenRouter.
        Assert.Equal("Descrição vinda do OpenRouter.", modelo.Descricao);
        Assert.Equal(new DateTime(2026, 9, 2), modelo.ReleaseDate!.Value);
        Assert.Equal(40.9, modelo.IntelligenceIndex!.Value);
        Assert.Equal(76.3, modelo.CodingIndex!.Value);
        Assert.Equal(40.2, modelo.AgenticIndex!.Value);
        // Não altera o objeto original (que pode vir de cache partilhada).
        Assert.Equal(string.Empty, gemini[0].Descricao);
        Assert.Null(gemini[0].IntelligenceIndex);
    }

    [Fact]
    public void Enriquecer_ModeloSemCorrespondencia_MantemDadosNulos()
    {
        var gemini = new List<GeminiCatalogModel> { new() { Id = "gemini-9.9-flash" } };
        var catalogoOpenRouter = new List<OpenRouterCatalogModel>
        {
            new() { Id = "google/gemini-3.8-flash", Descricao = "outro" }
        };

        var resultado = GeminiModelInfoEnricher.Enriquecer(gemini, catalogoOpenRouter);

        var modelo = Assert.Single(resultado);
        Assert.Equal(string.Empty, modelo.Descricao);
        Assert.Null(modelo.ReleaseDate);
        Assert.Null(modelo.IntelligenceIndex);
        Assert.Null(modelo.CodingIndex);
        Assert.Null(modelo.AgenticIndex);
    }

    [Fact]
    public void Enriquecer_CatalogoComIdsRepetidos_UsaOPrimeiroSemRebentar()
    {
        var gemini = new List<GeminiCatalogModel> { new() { Id = "gemini-3.8-flash" } };
        var catalogoOpenRouter = new List<OpenRouterCatalogModel>
        {
            new() { Id = "google/gemini-3.8-flash", IntelligenceIndex = 1 },
            new() { Id = "google/gemini-3.8-flash", IntelligenceIndex = 2 }
        };

        var resultado = GeminiModelInfoEnricher.Enriquecer(gemini, catalogoOpenRouter);

        Assert.Equal(1, Assert.Single(resultado).IntelligenceIndex!.Value);
    }
}

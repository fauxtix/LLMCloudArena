using LLMLocalCloudArena.Services.Helpers;

namespace LLMLocalCloudArena.Tests.Helpers;

public class OpenRouterHelperTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ExtrairAnoTreino_NuloOuVazio_RetornaDesconhecido(string? descricao)
    {
        Assert.Equal("Desconhecido", OpenRouterHelper.ExtrairAnoTreino(descricao));
    }

    [Theory]
    [InlineData("Modelo treinado em 2024", "2024")]
    [InlineData("Lançado no ano 2031", "2031")]
    [InlineData("Cutoff 2025 improvements", "2025")]
    public void ExtrairAnoTreino_EncontraAnoValido(string descricao, string esperado)
    {
        Assert.Equal(esperado, OpenRouterHelper.ExtrairAnoTreino(descricao));
    }

    [Theory]
    [InlineData("sem ano aqui")]
    [InlineData("treinado em 2019")] // fora do intervalo 2022-2039
    [InlineData("anos : 1999")]
    public void ExtrairAnoTreino_SemAnoNoIntervalo_RetornaVerDescricao(string descricao)
    {
        Assert.Equal("Ver descrição", OpenRouterHelper.ExtrairAnoTreino(descricao));
    }
}

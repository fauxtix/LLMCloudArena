using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using System.Globalization;

namespace LLMLocalCloudArena.Tests.Models;

public class OpenRouterCatalogModelTrainingYearTests
{
    [Fact]
    public void TrainingYear_IdOpenRouterFree_Retorna2024()
    {
        var m = new OpenRouterCatalogModel { Id = "openrouter/free" };
        Assert.Equal("2024", m.TrainingYear);
    }

    [Fact]
    public void TrainingYear_IdNaTabelaConhecimento_RetornaAnoMapeado()
    {
        var m = new OpenRouterCatalogModel { Id = "meta-llama/llama-3.1-8b-instruct" };
        Assert.Equal("2024", m.TrainingYear);

        var mistral = new OpenRouterCatalogModel { Id = "mistralai/mistral-7b" };
        Assert.Equal("2023", mistral.TrainingYear);
    }

    [Fact]
    public void TrainingYear_IdDesconhecidoComAnoNaDescricao_RetornaAnoDaDescricao()
    {
        var m = new OpenRouterCatalogModel
        {
            Id = "vendedor/novo-modelo-x",
            Descricao = "Model trained in 2025 with good benchmarks"
        };
        Assert.Equal("2025", m.TrainingYear);
    }

    [Fact]
    public void TrainingYear_IdDesconhecidoSemAnoNaDescricao_Fallback2024()
    {
        var m = new OpenRouterCatalogModel { Id = "vendedor/novo-modelo-x", Descricao = "sem ano" };
        Assert.Equal("2024", m.TrainingYear);
    }
}

public class DashboardStatsCoberturaTests
{
    [Fact]
    public void CoberturaPercentual_ComRespostas_CalculaPercentagem()
    {
        var stats = new DashboardStats { TotalRespostas = 200, RespostasAvaliadas = 50 };
        Assert.Equal(25.0, stats.CoberturaPercentual);
    }

    [Fact]
    public void CoberturaPercentual_SemRespostas_RetornaNull()
    {
        var stats = new DashboardStats { TotalRespostas = 0 };
        Assert.Null(stats.CoberturaPercentual);
    }

    [Fact]
    public void CoberturaPercentual_ArredondaAUnidade()
    {
        var stats = new DashboardStats { TotalRespostas = 3, RespostasAvaliadas = 1 };
        Assert.Equal(33.0, stats.CoberturaPercentual);
    }
}

public class BenchmarkResponseFormatadoresTests
{
    [Fact]
    public void TempoPuroFormatado_MinutosESegundos()
    {
        var r = new BenchmarkResponse { TempoPuroMs = 90000 };
        Assert.Equal("1:30", r.TempoPuroFormatado);
    }

    [Fact]
    public void TokensPorSegundoFormatado_UmaCasaDecimal()
    {
        var r = new BenchmarkResponse { TokensPorSegundo = 12.345 };
        Assert.Equal(12.345.ToString("F1", CultureInfo.InvariantCulture), r.TokensPorSegundoFormatado);
    }

    [Fact]
    public void TempoProcessamentoCurtoFormatado_MenosDe10Segundos()
    {
        var r = new BenchmarkResponse { TempoProcessamento = 5000 };
        Assert.Equal($"{5.0:F2}s", r.TempoProcessamentoCurtoFormatado);
    }

    [Fact]
    public void TempoProcessamentoCurtoFormatado_MaisDe10Segundos_UmaCasa()
    {
        var r = new BenchmarkResponse { TempoProcessamento = 12500 };
        Assert.Equal($"{12.5:F1}s", r.TempoProcessamentoCurtoFormatado);
    }

    [Fact]
    public void TemModeloResolvido_ComValor_DevolveTrue()
    {
        var r = new BenchmarkResponse { ModeloResolvido = "nvidia/llama-3.1-nemotron-ultra-253b:free" };
        Assert.True(r.TemModeloResolvido);
    }

    [Fact]
    public void TemModeloResolvido_Null_DevolveFalse()
    {
        var r = new BenchmarkResponse { ModeloResolvido = null };
        Assert.False(r.TemModeloResolvido);
    }

    [Fact]
    public void TemModeloResolvido_Vazio_DevolveFalse()
    {
        var r = new BenchmarkResponse { ModeloResolvido = "" };
        Assert.False(r.TemModeloResolvido);
    }
}

public class BenchmarkEvaluationTempoCargaFormatadoTests
{
    [Fact]
    public void TempoCargaFormatado_SemValor_RetornaND()
    {
        var m = new BenchmarkEvaluationModel { TempoCargaMs = 0 };
        Assert.Equal("n/d", m.TempoCargaFormatado);
    }

    [Fact]
    public void TempoCargaFormatado_ValorNegativo_RetornaND()
    {
        var m = new BenchmarkEvaluationModel { TempoCargaMs = -1 };
        Assert.Equal("n/d", m.TempoCargaFormatado);
    }

    [Fact]
    public void TempoCargaFormatado_ComValor_FormataMinutosSegundos()
    {
        var m = new BenchmarkEvaluationModel { TempoCargaMs = 5000 };
        Assert.Equal("0:05", m.TempoCargaFormatado);
    }
}

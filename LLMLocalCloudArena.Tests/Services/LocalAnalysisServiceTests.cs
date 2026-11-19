using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Resources;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Helpers;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace LLMLocalCloudArena.Tests.Services;

public class LocalAnalysisServiceTests
{
    private static LocalAnalysisService CriarServico()
    {
        var localizerMock = new Mock<IStringLocalizer<SharedResources>>();
        localizerMock.Setup(l => l[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, $"[{name}]", false));
        localizerMock.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] _) => new LocalizedString(name, $"[{name}]", false));

        var loggerMock = new Mock<ILogger<LocalAnalysisService>>();

        return new LocalAnalysisService(
            loggerMock.Object,
            localizerMock.Object,
            Options.Create(new JudgeScoreWeights()));
    }

    private static BenchmarkEvaluationModel Modelo(string nome, double tempoMs) => new()
    {
        NomeModelo = nome,
        TempoProcessamento = tempoMs
    };

    private static BenchmarkEvaluationModel ModeloComTokens(string nome, double tempoMs, int tokens) => new()
    {
        NomeModelo = nome,
        TempoProcessamento = tempoMs,
        TamanhoTokens = tokens
    };

    private static BenchmarkEvaluationModel ModeloComRating(string nome, double tempoMs, int? slot1, int? slot2) => new()
    {
        NomeModelo = nome,
        TempoProcessamento = tempoMs,
        Slot1Rating = slot1,
        Slot2Rating = slot2
    };

    private static BenchmarkEvaluationModel ModeloComPrompt(string nome, double tempoMs, string prompt) => new()
    {
        NomeModelo = nome,
        TempoProcessamento = tempoMs,
        TextoPrompt = prompt
    };

    [Fact]
    public async Task Analisar_ListaNula_RetornaResultadoSemLancar()
    {
        var servico = CriarServico();
        var resultado = await servico.AnalisarBenchmarksAsync(null!);
        Assert.NotNull(resultado);
        Assert.Equal("[Analysis.NoData]", resultado.Sumario);
    }

    [Fact]
    public async Task Analisar_ListaVazia_RetornaNoData()
    {
        var servico = CriarServico();
        var resultado = await servico.AnalisarBenchmarksAsync(new List<BenchmarkEvaluationModel>());
        Assert.NotNull(resultado);
        Assert.Equal("[Analysis.NoData]", resultado.Sumario);
    }

    [Fact]
    public async Task Analisar_DoisModelos_IdentificaOMaisRapidoPeloMenorTempo()
    {
        // Regressão da inversão corrigida: modelo mais rápido = MENOR TempoProcessamento
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            ModeloComTokens("Lento", 4000, 1),
            ModeloComTokens("Rapido", 2000, 1)
        };

        var resultado = await servico.AnalisarBenchmarksAsync(benchmarks);

        Assert.Equal("Rapido", resultado.ModeloMaisRapido);
        // Velocidade = 1000 / 2000 = 0.5 tok/s
        Assert.Equal(0.5, resultado.MaxTokensSec);
    }

    [Fact]
    public async Task Analisar_UmModelo_IdentificaMaisRapidoComoUnico()
    {
        var servico = CriarServico();
        var resultado = await servico.AnalisarBenchmarksAsync(new List<BenchmarkEvaluationModel>
        {
            ModeloComTokens("Unico", 1000, 1)
        });

        Assert.Equal("Unico", resultado.ModeloMaisRapido);
        Assert.Equal(1.0, resultado.MaxTokensSec);
    }

    [Fact]
    public async Task Analisar_ComRatings_IdentificaOMelhorAvaliado()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            ModeloComRating("Fraco", 2000, 2, 2),
            ModeloComRating("Forte", 3000, 5, 5)
        };

        var resultado = await servico.AnalisarBenchmarksAsync(benchmarks);

        Assert.Contains("Forte", resultado.ModeloMelhorAvaliado);
        Assert.Contains("5,00", resultado.ModeloMelhorAvaliado);
    }

    [Fact]
    public async Task Analisar_DuracaoFormatadaComMinutosESegundos()
    {
        var servico = CriarServico();
        var resultado = await servico.AnalisarBenchmarksAsync(new List<BenchmarkEvaluationModel>
        {
            Modelo("A", 1000)
        });

        Assert.Matches(@"^\d{2}:\d{2}$", resultado.TempoAnaliseFormatado);
    }

    [Fact]
    public async Task Analisar_UmUnicoPrompt_IncluiTemperaturaRecomendada()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            ModeloComPrompt("A", 1000, "Explica passo a passo como funciona uma API REST"),
            ModeloComPrompt("B", 2000, "Explica passo a passo como funciona uma API REST")
        };

        var resultado = await servico.AnalisarBenchmarksAsync(benchmarks);

        Assert.Contains("[Analysis.DetailTemperature]", resultado.LinhasAnaliseDetalhada);
    }

    [Fact]
    public async Task Analisar_VariosPrompts_NaoIncluiTemperaturaRecomendada()
    {
        var servico = CriarServico();
        var benchmarks = new List<BenchmarkEvaluationModel>
        {
            ModeloComPrompt("A", 1000, "Explica passo a passo como funciona uma API REST"),
            ModeloComPrompt("B", 2000, "Escreve um poema sobre o mar")
        };

        var resultado = await servico.AnalisarBenchmarksAsync(benchmarks);

        Assert.DoesNotContain("[Analysis.DetailTemperature]", resultado.LinhasAnaliseDetalhada);
    }

    [Fact]
    public async Task Analisar_PromptFactualDeHistoria_AnexaTopicoAoTema()
    {
        var localizerMock = new Mock<IStringLocalizer<SharedResources>>();
        localizerMock.Setup(l => l[It.IsAny<string>()])
            .Returns((string name) => new LocalizedString(name, $"[{name}]", false));

        string? rotuloTema = null;
        localizerMock.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()])
            .Returns((string name, object[] args) =>
            {
                if (name == "Analysis.DetailTemperature" && args.Length >= 2)
                    rotuloTema = args[1]?.ToString();

                return new LocalizedString(name, $"[{name}]", false);
            });

        var servico = new LocalAnalysisService(
            new Mock<ILogger<LocalAnalysisService>>().Object,
            localizerMock.Object,
            Options.Create(new JudgeScoreWeights()));

        await servico.AnalisarBenchmarksAsync(new List<BenchmarkEvaluationModel>
        {
            ModeloComPrompt("A", 1000, "quem foi o rei Dom Dinis (monarquia portuguesa)?")
        });

        Assert.Equal("[Analysis.ThemeFactual] — <strong class=\"analysis-topic\">[Analysis.TopicHistoria]</strong>", rotuloTema);
    }
}

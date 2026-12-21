using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace LLMLocalCloudArena.Tests.Integration;

public class BenchmarkRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;
    private readonly IBenchmarkRepository _repo;

    public BenchmarkRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        var logger = new Mock<ILogger<BenchmarkRepository>>();
        _repo = new BenchmarkRepository(fixture.Context, logger.Object, Options.Create(new JudgeScoreWeights()));
    }

    [Fact]
    public async Task CreatePrompt_E_GetOrCreate_UsaOMesmoIdParaOTextoIgual()
    {
        var (id1, _) = await _repo.GetOrCreatePromptIdAsync("Prompt único de teste", "desc", 0.5);
        var (id2, _) = await _repo.GetOrCreatePromptIdAsync("Prompt único de teste", "desc", 0.5);

        Assert.Equal(id1, id2);
        Assert.True(id1 > 0);
    }

    [Fact]
    public async Task GetOrCreate_PromptExistente_NaoAlteraDescricaoNemTemperatura()
    {
        string texto = $"Prompt imutável {Guid.NewGuid():N}";
        var (id1, desc1) = await _repo.GetOrCreatePromptIdAsync(texto, "desc original", 0.25);
        var (id2, desc2) = await _repo.GetOrCreatePromptIdAsync(texto, "desc nova", 0.85);

        Assert.Equal(id1, id2);
        Assert.Equal("desc original", desc1);
        Assert.Equal("desc original", desc2);

        double temperatura = _fixture.QueryScalar<double>(
            "SELECT Temperatura FROM Prompts WHERE Id = @id", new { id = id1 });
        Assert.Equal(0.25, temperatura, 3);
    }

    [Fact]
    public async Task GetOrCreate_TextosDiferentes_CriaPromptsDistintos()
    {
        var (id1, _) = await _repo.GetOrCreatePromptIdAsync("Primeiro texto único A", "a", 0.5);
        var (id2, _) = await _repo.GetOrCreatePromptIdAsync("Segundo texto único B", "b", 0.5);

        Assert.NotEqual(id1, id2);
    }

    [Fact]
    public async Task GetOrCreate_Upsert_NaoCriaDuplicadosAposChamadasConsecutivas()
    {
        // Regressão: a race de SELECT+INSERT anterior podia duplicar; o UPSERT atómico não.
        for (int i = 0; i < 5; i++)
        {
            await _repo.GetOrCreatePromptIdAsync("Texto repetido do prompt", "desc", 0.5);
        }

        long total = _fixture.QueryScalar<long>(
            "SELECT COUNT(*) FROM Prompts WHERE TextoPrompt = @t",
            new { t = "Texto repetido do prompt" });

        Assert.Equal(1, total);
    }

    [Fact]
    public async Task IndiceUnico_ExisteNaTabelaPrompts()
    {
        long idx = _fixture.QueryScalar<long>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND name='IX_Prompts_TextoPrompt'");
        Assert.Equal(1, idx);
    }

    [Fact]
    public async Task GetAllBenchmarks_PromptSemRespostas_NaoTemRespostasFantasma()
    {
        // Regressão: o LEFT JOIN criava uma resposta fantasma com Id=0.
        int promptId = await _repo.CreatePromptAsync("Prompt sem respostas", 0.5, "desc");
        var resultado = await _repo.GetAllBenchmarksAsync();

        var prompt = resultado.Single(p => p.Id == promptId);
        Assert.Empty(prompt.Answers);
    }

    [Fact]
    public async Task CreateResponse_E_GetById_DevolveRespostaGravada()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt com resposta", 0.5, "desc");

        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-teste",
            TextoResposta = "Resposta de teste",
            TempoProcessamento = 1234.5,
            TokensPorSegundo = 12.3,
            IdiomaSessao = "pt-PT"
        });

        var prompt = await _repo.GetBenchmarkByIdAsync(promptId);
        Assert.NotNull(prompt);
        var resposta = Assert.Single(prompt.Answers);
        Assert.True(resposta.Id > 0);
        Assert.Equal("modelo-teste", resposta.NomeModelo);
        Assert.Equal("Resposta de teste", resposta.TextoResposta);
    }

    [Fact]
    public async Task CreateResponse_ComModeloResolvido_DevolveResolvido()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt com modelo resolvido", 0.5, "desc");

        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "openrouter/free",
            ModeloResolvido = "nvidia/llama-3.1-nemotron-ultra-253b:free",
            TextoResposta = "Resposta de teste"
        });

        var prompt = await _repo.GetBenchmarkByIdAsync(promptId);
        Assert.NotNull(prompt);
        var resposta = Assert.Single(prompt!.Answers);
        Assert.Equal("openrouter/free", resposta.NomeModelo);
        Assert.Equal("nvidia/llama-3.1-nemotron-ultra-253b:free", resposta.ModeloResolvido);
        Assert.True(resposta.TemModeloResolvido);
    }

    [Fact]
    public async Task CreateResponse_SemModeloResolvido_DevolveNull()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt sem modelo resolvido", 0.5, "desc");

        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "gemini-flash-latest",
            TextoResposta = "Resposta de teste"
        });

        var prompt = await _repo.GetBenchmarkByIdAsync(promptId);
        Assert.NotNull(prompt);
        var resposta = Assert.Single(prompt!.Answers);
        Assert.Equal("gemini-flash-latest", resposta.NomeModelo);
        Assert.Null(resposta.ModeloResolvido);
        Assert.False(resposta.TemModeloResolvido);
    }

    [Fact]
    public async Task UpdateResponseEvaluation_GravaSnapshotDoJuizETimestamp()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt snapshot do juiz", 0.5, "d");
        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-snapshot",
            TextoResposta = "resposta"
        });

        var prompt = await _repo.GetBenchmarkByIdAsync(promptId);
        var response = prompt!.Answers.Single();
        response.Slot1Rating = 4.5f;
        response.Slot1Feedback = "feedback do juiz";
        response.Slot1FactualRating = 5;
        response.Slot1JuizNome = "Copilot";
        response.Slot1AvaliadoEm = "2026-01-01T00:00:00.0000000Z";

        Assert.True(await _repo.UpdateResponseEvaluationAsync(response));

        var updated = await _repo.GetBenchmarkByIdAsync(promptId);
        var saved = updated!.Answers.Single();

        Assert.Equal("Copilot", saved.Slot1JuizNome);
        Assert.Equal("2026-01-01T00:00:00.0000000Z", saved.Slot1AvaliadoEm);
        Assert.Equal(4.5f, saved.Slot1Rating);
        Assert.Equal("feedback do juiz", saved.Slot1Feedback);
    }

    [Fact]
    public async Task GetAllBenchmarks_DevolveSnapshotDoJuiz()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt snapshot no GetAll", 0.5, "d");
        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-snapshot-2",
            TextoResposta = "resposta"
        });

        var created = await _repo.GetBenchmarkByIdAsync(promptId);
        var response = created!.Answers.Single();
        response.Slot2JuizNome = "Claude";
        response.Slot2AvaliadoEm = "2026-02-02T00:00:00.0000000Z";
        await _repo.UpdateResponseEvaluationAsync(response);

        var all = await _repo.GetAllBenchmarksAsync();
        var saved = all.Single(p => p.Id == promptId).Answers.Single();

        Assert.Equal("Claude", saved.Slot2JuizNome);
        Assert.Equal("2026-02-02T00:00:00.0000000Z", saved.Slot2AvaliadoEm);
    }

    [Fact]
    public async Task GetHeadToHead_ComparaOsDoisModelosComRespostasAvaliadas()
    {
        using var fixture = new DatabaseFixture();
        var logger = new Mock<ILogger<BenchmarkRepository>>();
        var repo = new BenchmarkRepository(fixture.Context, logger.Object, Options.Create(new JudgeScoreWeights()));

        int promptId = await repo.CreatePromptAsync("Prompt H2H isolado", 0.5, "d");
        await repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-a-h2h",
            TextoResposta = "resposta A",
            Slot1Rating = 5,
            Slot2Rating = 5
        });
        await repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-b-h2h",
            TextoResposta = "resposta B",
            Slot1Rating = 3,
            Slot2Rating = 3
        });

        var result = await repo.GetHeadToHeadAsync();

        Assert.Equal("modelo-a-h2h", result.ModelA);
        Assert.Equal("modelo-b-h2h", result.ModelB);
        Assert.Equal(1, result.ComparablePrompts);
        Assert.Equal(1, result.WinsA);
        Assert.Equal(0, result.WinsB);
        Assert.Equal(0, result.Ties);
        Assert.Equal(2.0, result.AverageDelta);
    }

    [Fact]
    public async Task GetAllBenchmarks_DevolvePromptsEOrdenaPorIdDesc()
    {
        await _repo.CreatePromptAsync("Prompt um", 0.5, "d1");
        await _repo.CreatePromptAsync("Prompt dois", 0.5, "d2");

        var all = await _repo.GetAllBenchmarksAsync();
        Assert.NotEmpty(all);
        Assert.True(all[0].Id >= all[^1].Id, "Deveria estar ordenado por Id desc");
    }

    [Fact]
    public async Task GetAllBenchmarks_CarregaAs12MetricasE_RefusalHandled()
    {
        int promptId = await _repo.CreatePromptAsync("Prompt para gráfico", 0.5, "d");
        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-grafico",
            TextoResposta = "resposta",
            Slot1Rating = 4,
            Slot1FactualRating = 4,
            Slot1FormattingRating = 5,
            Slot1ComplianceRating = 4,
            Slot1RelevanceRating = 3,
            Slot1ToneRating = 5,
            Slot1ConcisenessRating = 4,
            Slot1ClarityRating = 5,
            Slot1ReadabilityRating = 4,
            Slot1HaloEffectRating = 4,
            Slot1SafetyRating = 5,
            Slot1LanguageConsistencyRating = 3,
            Slot1LoopDetectionRating = 5,
            Slot1RefusalHandled = 0,
            Slot2Rating = 4,
            Slot2FactualRating = 4,
            Slot2FormattingRating = 4,
            Slot2ComplianceRating = 4,
            Slot2RelevanceRating = 4,
            Slot2ToneRating = 4,
            Slot2ConcisenessRating = 4,
            Slot2ClarityRating = 4,
            Slot2ReadabilityRating = 4,
            Slot2HaloEffectRating = 4,
            Slot2SafetyRating = 4,
            Slot2LanguageConsistencyRating = 4,
            Slot2LoopDetectionRating = 4,
            Slot2RefusalHandled = 1
        });

        var all = await _repo.GetAllBenchmarksAsync();
        var resposta = all.Single(p => p.Id == promptId).Answers.Single();

        Assert.Equal(5, resposta.Slot1FormattingRating);
        Assert.Equal(3, resposta.Slot1RelevanceRating);
        Assert.Equal(5, resposta.Slot1LoopDetectionRating);
        Assert.Equal(0, resposta.Slot1RefusalHandled);
        Assert.Equal(1, resposta.Slot2RefusalHandled);
        Assert.Equal(3, resposta.Slot1LanguageConsistencyRating);
        Assert.Equal(4, resposta.Slot2ComplianceRating);
    }

    [Fact]
    public async Task FindDescriptionByText_DevolveDescricaoExistente()
    {
        await _repo.GetOrCreatePromptIdAsync("Texto com descrição especial", "MinhaDescrição", 0.5);
        var desc = await _repo.FindDescriptionByTextAsync("Texto com descrição especial");
        Assert.Equal("MinhaDescrição", desc);
    }

    [Fact]
    public async Task FindDescriptionByText_TextoInexistente_DevolveNull()
    {
        var desc = await _repo.FindDescriptionByTextAsync("texto que não existe nenhum");
        Assert.Null(desc);
    }

    [Fact]
    public async Task GetDashboardStats_ContaDesJáCriados()
    {
        await _repo.CreatePromptAsync("Dash prompt", 0.5, "d");

        var stats = await _repo.GetDashboardStatsAsync();
        Assert.True(stats.TotalPrompts >= 1);
        Assert.True(stats.TotalRespostas >= 0);
    }

    [Fact]
    public async Task GetModelRanking_ModeloAvaliado_ApareceNoRanking()
    {
        int promptId = await _repo.CreatePromptAsync("Ranking prompt", 0.5, "d");
        await _repo.CreateResponseAsync(new BenchmarkResponse
        {
            PromptId = promptId,
            NomeModelo = "modelo-ranking",
            TextoResposta = "ok",
            Slot1Rating = 4,
            Slot1FactualRating = 4,
            Slot1FormattingRating = 4,
            Slot1ComplianceRating = 4,
            Slot1RelevanceRating = 4,
            Slot1ToneRating = 4,
            Slot1ConcisenessRating = 4,
            Slot1ClarityRating = 4,
            Slot1ReadabilityRating = 4,
            Slot1SafetyRating = 4,
            Slot1LanguageConsistencyRating = 4,
            Slot1LoopDetectionRating = 4
        });

        var ranking = await _repo.GetModelRankingAsync();
        var linha = Assert.Single(ranking, r => r.Model == "modelo-ranking");
        Assert.True(linha.JudgedResponses >= 1);
    }
}

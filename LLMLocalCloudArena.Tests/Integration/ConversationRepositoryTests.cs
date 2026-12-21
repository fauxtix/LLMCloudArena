using Dapper;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Implementations.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using Microsoft.Extensions.Logging;
using Moq;

namespace LLMLocalCloudArena.Tests.Integration;

public class ConversationRepositoryTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;
    private readonly IConversationRepository _repo;

    public ConversationRepositoryTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
        var logger = new Mock<ILogger<ConversationRepository>>();
        _repo = new ConversationRepository(fixture.Context, logger.Object);
    }

    [Fact]
    public async Task Create_EDeveleListarConversa()
    {
        int id = await _repo.CreateConversationAsync("Título teste", "modelo-x", "descrição");

        Assert.True(id > 0);
        var conversas = await _repo.GetConversationsAsync();
        var conv = Assert.Single(conversas, c => c.Id == id);
        Assert.Equal("Título teste", conv.Titulo);
        Assert.Equal("modelo-x", conv.NomeModelo);
        Assert.Equal("descrição", conv.Descricao);
    }

    [Fact]
    public async Task AddMessage_EDeveleCarregarMensagem()
    {
        int id = await _repo.CreateConversationAsync("Conversa msg", "m");

        var msg = new ChatConversationMessage
        {
            ConversationId = id,
            Role = "user",
            Content = "Olá mundo",
            Temperature = 0.5,
            Timestamp = DateTime.UtcNow
        };
        bool ok = await _repo.AddMessageAsync(msg);

        Assert.True(ok);
        var mensagens = await _repo.GetMessagesAsync(id);
        var carregada = Assert.Single(mensagens);
        Assert.True(carregada.Id > 0);
        Assert.Equal("Olá mundo", carregada.Content);
    }

    [Fact]
    public async Task UpdateDescricao_AlteraTexto()
    {
        int id = await _repo.CreateConversationAsync("T1", "m");
        bool ok = await _repo.UpdateDescricaoAsync(id, "nova descrição");

        Assert.True(ok);
        var conv = (await _repo.GetConversationsAsync()).Single(c => c.Id == id);
        Assert.Equal("nova descrição", conv.Descricao);
    }

    [Fact]
    public async Task DeleteConversa_RemoveConversaEEsperaVazio()
    {
        int id = await _repo.CreateConversationAsync("A apagar", "m");
        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = id,
            Role = "user",
            Content = "Mensagem a apagar em cascade",
            Timestamp = DateTime.UtcNow
        });

        bool ok = await _repo.DeleteConversationAsync(id);

        Assert.True(ok);
        var conversas = await _repo.GetConversationsAsync();
        Assert.DoesNotContain(conversas, c => c.Id == id);
        Assert.Empty(await _repo.GetMessagesAsync(id));
    }

    [Fact]
    public async Task GetAllForExport_E_Import_RoundTrip()
    {
        int id = await _repo.CreateConversationAsync("Exportar", "m");
        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = id,
            Role = "assistant",
            Content = "Conteúdo exportado",
            Reasoning = "raciocínio",
            Temperature = 0.7,
            Timestamp = DateTime.UtcNow
        });

        var exportado = await _repo.GetAllForExportAsync();
        var minhaConv = Assert.Single(exportado, c => c.Titulo == "Exportar");
        Assert.NotEmpty(minhaConv.Mensagens);
        Assert.Equal("Conteúdo exportado", minhaConv.Mensagens[0].Content);

        var (convCount, msgCount) = await _repo.ImportAsync(exportado);

        Assert.Equal(msgCount, exportado.Sum(c => c.Mensagens.Count));
        Assert.True(msgCount >= 1);
    }

    [Fact]
    public async Task GetConversationIdsLinkedToBenchmarks_DetetaPromptComResposta()
    {
        string textoPrompt = $"Prompt benchmark {Guid.NewGuid():N}";
        int id = await _repo.CreateConversationAsync("Com benchmark", "m");
        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = id,
            Role = "user",
            Content = textoPrompt,
            Timestamp = DateTime.UtcNow
        });

        int promptId = _fixture.QueryScalar<int>(
            @"INSERT INTO Prompts (Descricao, TextoPrompt, DataCriacao, Temperatura)
              VALUES (NULL, @Texto, @Data, 0); SELECT last_insert_rowid();",
            new { Texto = textoPrompt, Data = DateTime.UtcNow.ToString("o") });

        using (var connection = _fixture.Context.CreateConnection())
        {
            await connection.ExecuteAsync(
                "INSERT INTO Respostas (PromptId, NomeModelo, TextoResposta) VALUES (@PromptId, 'modelo', 'resposta');",
                new { PromptId = promptId });
        }

        int outra = await _repo.CreateConversationAsync("Sem benchmark", "m");
        var protegidas = await _repo.GetConversationIdsLinkedToBenchmarksAsync([id, outra]);

        Assert.Contains(id, protegidas);
        Assert.DoesNotContain(outra, protegidas);
    }

    [Fact]
    public async Task GetConversationIdsLinkedToBenchmarks_IgnoraPromptSemResposta()
    {
        string textoPrompt = $"Prompt sem resposta {Guid.NewGuid():N}";
        int id = await _repo.CreateConversationAsync("Prompt orfao", "m");
        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = id,
            Role = "user",
            Content = textoPrompt,
            Timestamp = DateTime.UtcNow
        });

        using (var connection = _fixture.Context.CreateConnection())
        {
            await connection.ExecuteAsync(
                @"INSERT INTO Prompts (Descricao, TextoPrompt, DataCriacao, Temperatura)
                  VALUES (NULL, @Texto, @Data, 0);",
                new { Texto = textoPrompt, Data = DateTime.UtcNow.ToString("o") });
        }

        var protegidas = await _repo.GetConversationIdsLinkedToBenchmarksAsync([id]);

        Assert.DoesNotContain(id, protegidas);
    }

    [Fact]
    public async Task DeleteConversationsExcept_PreservaAbertaEComBenchmark()
    {
        string textoPrompt = $"Prompt histórico {Guid.NewGuid():N}";
        int aberta = await _repo.CreateConversationAsync("Aberta", "m");
        int comBenchmark = await _repo.CreateConversationAsync("Com benchmark", "m");
        int normal = await _repo.CreateConversationAsync("Normal", "m");

        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = comBenchmark,
            Role = "user",
            Content = textoPrompt,
            Timestamp = DateTime.UtcNow
        });
        await _repo.AddMessageAsync(new ChatConversationMessage
        {
            ConversationId = normal,
            Role = "user",
            Content = "Mensagem a apagar",
            Timestamp = DateTime.UtcNow
        });

        int promptId = _fixture.QueryScalar<int>(
            @"INSERT INTO Prompts (Descricao, TextoPrompt, DataCriacao, Temperatura)
              VALUES (NULL, @Texto, @Data, 0); SELECT last_insert_rowid();",
            new { Texto = textoPrompt, Data = DateTime.UtcNow.ToString("o") });
        using (var connection = _fixture.Context.CreateConnection())
        {
            await connection.ExecuteAsync(
                "INSERT INTO Respostas (PromptId, NomeModelo, TextoResposta) VALUES (@PromptId, 'modelo', 'resposta');",
                new { PromptId = promptId });
        }

        bool ok = await _repo.DeleteConversationsExceptAsync([aberta, comBenchmark]);

        Assert.True(ok);
        var restantes = await _repo.GetConversationsAsync();
        Assert.Contains(restantes, c => c.Id == aberta);
        Assert.Contains(restantes, c => c.Id == comBenchmark);
        Assert.DoesNotContain(restantes, c => c.Id == normal);
        Assert.Empty(await _repo.GetMessagesAsync(normal));
        Assert.NotEmpty(await _repo.GetMessagesAsync(comBenchmark));
    }

    [Fact]
    public async Task DeleteConversationsExcept_SemPreservados_ApagaTudo()
    {
        int primeira = await _repo.CreateConversationAsync($"{Guid.NewGuid():N}", "m");
        int segunda = await _repo.CreateConversationAsync($"{Guid.NewGuid():N}", "m");

        bool ok = await _repo.DeleteConversationsExceptAsync([]);

        Assert.True(ok);
        var restantes = await _repo.GetConversationsAsync();
        Assert.DoesNotContain(restantes, c => c.Id == primeira);
        Assert.DoesNotContain(restantes, c => c.Id == segunda);
    }

    [Fact]
    public async Task Import_ErroDuranteGravacao_FazRollbackEDevolveZero()
    {
        string titulo = $"Import rollback {Guid.NewGuid():N}";
        var itens = new List<ConversationExportItem>
        {
            new()
            {
                Titulo = titulo,
                NomeModelo = "m",
                DataCriacao = DateTime.UtcNow,
                DataUltimaAtividade = DateTime.UtcNow,
                Mensagens =
                [
                    new ChatConversationMessage
                    {
                        Role = "user",
                        Content = null!,
                        Timestamp = DateTime.UtcNow
                    }
                ]
            }
        };

        var (convCount, msgCount) = await _repo.ImportAsync(itens);

        Assert.Equal(0, convCount);
        Assert.Equal(0, msgCount);
        var conversas = await _repo.GetConversationsAsync();
        Assert.DoesNotContain(conversas, c => c.Titulo == titulo);
    }

    [Fact]
    public async Task Import_ListaNula_RetornaZero()
    {
        var (convCount, msgCount) = await _repo.ImportAsync(null!);
        Assert.Equal((0, 0), (convCount, msgCount));
    }
}

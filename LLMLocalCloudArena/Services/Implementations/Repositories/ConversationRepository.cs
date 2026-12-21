using Dapper;
using LLMLocalCloudArena.Models.DTO;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;

namespace LLMLocalCloudArena.Services.Implementations.Repositories;

public class ConversationRepository : IConversationRepository
{
    private readonly IDapperContext _context;
    private readonly ILogger<ConversationRepository> _logger;

    public ConversationRepository(IDapperContext context, ILogger<ConversationRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> CreateConversationAsync(string titulo, string nomeModelo, string? descricao = null)
    {
        var sql = @"INSERT INTO Conversas (Titulo, Descricao, NomeModelo, DataCriacao, DataUltimaAtividade)
                    VALUES (@Titulo, @Descricao, @NomeModelo, @DataCriacao, @DataUltimaAtividade);
                    SELECT last_insert_rowid();";
        try
        {
            using var connection = _context.CreateConnection();
            var now = DateTime.UtcNow.ToString("o");
            return await connection.ExecuteScalarAsync<int>(sql, new { Titulo = titulo, Descricao = descricao, NomeModelo = nomeModelo, DataCriacao = now, DataUltimaAtividade = now });
        }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao criar conversa"); return 0; }
    }

    public async Task<bool> UpdateDescricaoAsync(int conversationId, string descricao)
    {
        var sql = "UPDATE Conversas SET Descricao = @Descricao WHERE Id = @Id;";
        try { using var c = _context.CreateConnection(); return await c.ExecuteAsync(sql, new { Id = conversationId, Descricao = descricao }) > 0; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao atualizar descrição"); return false; }
    }

    public async Task<bool> AddMessageAsync(ChatConversationMessage message)
    {
        var sql = @"INSERT INTO ConversaMensagens (ConversationId, Role, Content, Reasoning, Temperature, ElapsedTime, Timestamp)
                    VALUES (@ConversationId, @Role, @Content, @Reasoning, @Temperature, @ElapsedTime, @Timestamp);";
        try { using var c = _context.CreateConnection(); await c.ExecuteAsync(sql, new { message.ConversationId, message.Role, message.Content, message.Reasoning, message.Temperature, message.ElapsedTime, Timestamp = message.Timestamp.ToString("o") }); return true; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao gravar mensagem"); return false; }
    }

    public async Task<bool> TouchConversationAsync(int conversationId)
    {
        var sql = "UPDATE Conversas SET DataUltimaAtividade = @DataUltimaAtividade WHERE Id = @Id;";
        try { using var c = _context.CreateConnection(); return await c.ExecuteAsync(sql, new { Id = conversationId, DataUltimaAtividade = DateTime.UtcNow.ToString("o") }) > 0; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao atualizar atividade"); return false; }
    }

    public async Task<List<ChatConversation>> GetConversationsAsync()
    {
        var sql = "SELECT Id, Titulo, Descricao, NomeModelo, DataCriacao, DataUltimaAtividade FROM Conversas ORDER BY DataUltimaAtividade DESC;";
        try { using var c = _context.CreateConnection(); return [.. await c.QueryAsync<ChatConversation>(sql)]; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao listar conversas"); return []; }
    }

    public async Task<List<ChatConversationMessage>> GetMessagesAsync(int conversationId)
    {
        var sql = "SELECT Id, ConversationId, Role, Content, Reasoning, Temperature, ElapsedTime, Timestamp FROM ConversaMensagens WHERE ConversationId = @ConversationId ORDER BY Id ASC;";
        try { using var c = _context.CreateConnection(); return [.. await c.QueryAsync<ChatConversationMessage>(sql, new { ConversationId = conversationId })]; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao carregar mensagens"); return []; }
    }

    public async Task<HashSet<int>> GetConversationIdsLinkedToBenchmarksAsync(IEnumerable<int> conversationIds)
    {
        var ids = conversationIds?.Distinct().ToList() ?? [];
        if (ids.Count == 0) return [];

        // Não existe FK entre Conversas e Prompts/Respostas; a ligação é feita pelo texto
        // do prompt do utilizador, que é exatamente o que é gravado em Prompts.TextoPrompt.
        // Em caso de falha protege-se tudo (nunca desbloquear eliminações por erro de leitura).
        const string sql = @"
            SELECT DISTINCT cm.ConversationId
            FROM ConversaMensagens cm
            INNER JOIN Prompts p ON p.TextoPrompt = cm.Content
            WHERE cm.Role = 'user'
              AND cm.ConversationId IN @Ids
              AND EXISTS (SELECT 1 FROM Respostas r WHERE r.PromptId = p.Id);";

        try
        {
            using var c = _context.CreateConnection();
            var result = await c.QueryAsync<int>(sql, new { Ids = ids });
            return [.. result];
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao identificar conversas ligadas a benchmarks");
            return [.. ids];
        }
    }

    public async Task<bool> DeleteConversationAsync(int conversationId)
    {
        var sql = "DELETE FROM Conversas WHERE Id = @Id; PRAGMA optimize;";
        try { using var c = _context.CreateConnection(); return await c.ExecuteAsync(sql, new { Id = conversationId }) > 0; }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao apagar conversa"); return false; }
    }

    public async Task<bool> DeleteConversationsExceptAsync(IEnumerable<int> conversationIdsToPreserve)
    {
        var ids = conversationIdsToPreserve?.Distinct().ToList() ?? [];
        var sql = ids.Count == 0
            ? "DELETE FROM Conversas; PRAGMA optimize;"
            : "DELETE FROM Conversas WHERE Id NOT IN @Ids; PRAGMA optimize;";
        try
        {
            using var c = _context.CreateConnection();
            await c.ExecuteAsync(sql, new { Ids = ids });
            return true;
        }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao apagar histórico de conversas"); return false; }
    }

    public async Task<List<ConversationExportItem>> GetAllForExportAsync()
    {
        var resultado = new List<ConversationExportItem>();
        try
        {
            using var c = _context.CreateConnection();
            var conversas = await c.QueryAsync<ChatConversation>("SELECT Id, Titulo, Descricao, NomeModelo, DataCriacao, DataUltimaAtividade FROM Conversas ORDER BY DataCriacao ASC;");
            foreach (var conv in conversas)
            {
                var msgs = await GetMessagesAsync(conv.Id);
                resultado.Add(new ConversationExportItem { Titulo = conv.Titulo, Descricao = conv.Descricao, NomeModelo = conv.NomeModelo, DataCriacao = conv.DataCriacao, DataUltimaAtividade = conv.DataUltimaAtividade, Mensagens = msgs });
            }
        }
        catch (Exception ex) { _logger.LogError(ex, "Falha ao exportar conversas"); }
        return resultado;
    }

    public async Task<(int Conversas, int Mensagens)> ImportAsync(List<ConversationExportItem> itens)
    {
        int contagemConversas = 0, contagemMensagens = 0;
        if (itens is null || itens.Count == 0) return (0, 0);
        try
        {
            using var c = _context.CreateConnection();
            using var tx = c.BeginTransaction();
            foreach (var item in itens)
            {
                int novoId = await c.ExecuteScalarAsync<int>(@"INSERT INTO Conversas (Titulo, Descricao, NomeModelo, DataCriacao, DataUltimaAtividade) VALUES (@Titulo, @Descricao, @NomeModelo, @DataCriacao, @DataUltimaAtividade); SELECT last_insert_rowid();",
                    new { item.Titulo, item.Descricao, item.NomeModelo, DataCriacao = item.DataCriacao.ToString("o"), DataUltimaAtividade = item.DataUltimaAtividade.ToString("o") }, tx);
                if (novoId == 0) continue;
                contagemConversas++;
                foreach (var msg in item.Mensagens)
                {
                    await c.ExecuteAsync(@"INSERT INTO ConversaMensagens (ConversationId, Role, Content, Reasoning, Temperature, ElapsedTime, Timestamp) VALUES (@ConversationId, @Role, @Content, @Reasoning, @Temperature, @ElapsedTime, @Timestamp);",
                        new { ConversationId = novoId, msg.Role, msg.Content, msg.Reasoning, msg.Temperature, msg.ElapsedTime, Timestamp = msg.Timestamp.ToString("o") }, tx);
                    contagemMensagens++;
                }
            }
            tx.Commit();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Falha ao importar conversas");
            return (0, 0);
        }
        return (contagemConversas, contagemMensagens);
    }
}

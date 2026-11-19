using Dapper;
using LLMLocalCloudArena.Models.Entities;
using LLMLocalCloudArena.Services.Interfaces.Repositories;
using LLMLocalCloudArena.Services.Interfaces.Services;

namespace LLMLocalCloudArena.Services.Implementations.Repositories;

public class LogRepository : ILogRepository
{
    private readonly IDapperContext _context;
    private readonly ILogger<LogRepository> _logger;

    public LogRepository(IDapperContext context, ILogger<LogRepository> logger) { _context = context; _logger = logger; }

    public async Task<List<LogEntity>> GetAllLogsAsync() { using var c = _context.CreateConnection(); return [.. await c.QueryAsync<LogEntity>("SELECT * FROM Logs ORDER BY Id DESC;")]; }
    public async Task<LogEntity?> GetLogByIdAsync(int id) { using var c = _context.CreateConnection(); return await c.QueryFirstOrDefaultAsync<LogEntity>("SELECT * FROM Logs WHERE Id = @Id;", new { Id = id }); }
    public async Task<bool> DeleteAllLogsAsync() { try { using var c = _context.CreateConnection(); await c.ExecuteAsync("DELETE FROM Logs; PRAGMA optimize;"); return true; } catch (Exception ex) { _logger.LogError(ex, "Erro ao apagar logs"); return false; } }
    public async Task DeleteLogsByIdsAsync(IEnumerable<int> ids) { if (ids == null || !ids.Any()) return; using var c = _context.CreateConnection(); await c.ExecuteAsync("DELETE FROM Logs WHERE Id IN @Ids; PRAGMA optimize;", new { Ids = ids }); }
    public async Task DeleteLogByIdAsync(int id) { if (id < 1) return; using var c = _context.CreateConnection(); await c.ExecuteAsync("DELETE FROM Logs WHERE Id = @Id; PRAGMA optimize;", new { Id = id }); }
}

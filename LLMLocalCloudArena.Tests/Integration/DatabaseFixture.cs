using LLMLocalCloudArena.Services.Helpers;
using LLMLocalCloudArena.Services.Implementations.Services;
using LLMLocalCloudArena.Services.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace LLMLocalCloudArena.Tests.Integration;

/// <summary>
/// Cria um contexto Dapper ligado a um ficheiro SQLite temporário, com o schema
/// inicializado e os type handlers registados (espelho do arranque da aplicação).
/// </summary>
public sealed class DatabaseFixture : IDisposable
{
    private readonly string _dbPath;

    public string DbPath => _dbPath;

    public DatabaseFixture()
    {
        SqliteTypeHandlers.Register();

        // Ficheiro temporário único por instância (a base :memory: não persiste entre conexões).
        _dbPath = Path.Combine(Path.GetTempPath(), $"llmarena_test_{Guid.NewGuid():N}.db");
        Context = CriarContexto();
        DatabaseSchemaInitializer.EnsureSchema(Context);
    }

    public IDapperContext Context { get; }

    private DapperContext CriarContexto()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SqliteConnection"] = $"Data Source={_dbPath}"
            })
            .Build();

        return new DapperContext(config);
    }

    // Utilitário para inspecionar o estado do banco fora das classes de repositório.
    public T QueryScalar<T>(string sql, object? param = null)
    {
        using var connection = Context.CreateConnection();
        return Dapper.SqlMapper.ExecuteScalar<T>(connection, sql, param);
    }

    public void Dispose()
    {
        SqliteConnectionHelper.TryDelete(_dbPath);
    }
}

public static class SqliteConnectionHelper
{
    public static void TryDelete(string path)
    {
        try
        {
            foreach (var suffix in new[] { "", "-wal", "-shm" })
            {
                var file = path + suffix;
                if (File.Exists(file)) File.Delete(file);
            }
        }
        catch
        {
            // cleanup best-effort
        }
    }
}

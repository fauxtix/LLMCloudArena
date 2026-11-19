using Dapper;
using LLMLocalCloudArena.Services.Interfaces.Services;
using System.Data;

namespace LLMLocalCloudArena.Services.Implementations.Services;

public static class DatabaseSchemaInitializer
{
    private sealed class TableColumn
    {
        public string? Name { get; set; }
    }

    public static void EnsureSchema(IDapperContext context)
    {
        using var connection = context.CreateConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS ""Prompts"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""Descricao"" TEXT,
                ""TextoPrompt"" TEXT NOT NULL,
                ""DataCriacao"" TEXT NOT NULL,
                ""Temperatura"" REAL
            );

            CREATE TABLE IF NOT EXISTS ""Respostas"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""PromptId"" INTEGER NOT NULL,
                ""NomeModelo"" TEXT NOT NULL,
                ""ModeloResolvido"" TEXT,
                ""TextoResposta"" TEXT NOT NULL,
                ""TempoProcessamento"" REAL,
                ""TokensPorSegundo"" REAL,
                ""TempoPuroMs"" REAL,
                ""TempoCargaMs"" REAL,
                ""TamanhoTokens"" INTEGER,
                ""IdiomaSessao"" TEXT,

                ""Slot1Rating"" NUMERIC,
                ""Slot1Feedback"" TEXT,
                ""Slot1Recommendation"" TEXT,
                ""Slot1FactualRating"" INTEGER,
                ""Slot1FormattingRating"" INTEGER,
                ""Slot1ComplianceRating"" INTEGER,
                ""Slot1RelevanceRating"" INTEGER,
                ""Slot1ToneRating"" INTEGER,
                ""Slot1ConcisenessRating"" INTEGER,
                ""Slot1ClarityRating"" INTEGER,
                ""Slot1ReadabilityRating"" INTEGER,
                ""Slot1HaloEffectRating"" INTEGER,
                ""Slot1SafetyRating"" INTEGER,
                ""Slot1LanguageConsistencyRating"" INTEGER,
                ""Slot1LoopDetectionRating"" INTEGER,
                ""Slot1RefusalHandled"" INTEGER,

                ""Slot2Rating"" NUMERIC,
                ""Slot2Feedback"" TEXT,
                ""Slot2Recommendation"" TEXT,
                ""Slot2FactualRating"" INTEGER,
                ""Slot2FormattingRating"" INTEGER,
                ""Slot2ComplianceRating"" INTEGER,
                ""Slot2RelevanceRating"" INTEGER,
                ""Slot2ToneRating"" INTEGER,
                ""Slot2ConcisenessRating"" INTEGER,
                ""Slot2ClarityRating"" INTEGER,
                ""Slot2ReadabilityRating"" INTEGER,
                ""Slot2HaloEffectRating"" INTEGER,
                ""Slot2SafetyRating"" INTEGER,
                ""Slot2LanguageConsistencyRating"" INTEGER,
                ""Slot2LoopDetectionRating"" INTEGER,
                ""Slot2RefusalHandled"" INTEGER,

                ""Slot1Origem"" TEXT,
                ""Slot2Origem"" TEXT,

                ""Slot1JuizNome"" TEXT,
                ""Slot2JuizNome"" TEXT,
                ""Slot1AvaliadoEm"" TEXT,
                ""Slot2AvaliadoEm"" TEXT,

                FOREIGN KEY (""PromptId"") REFERENCES ""Prompts"" (""Id"") ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ""Conversas"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""Titulo"" TEXT,
                ""Descricao"" TEXT,
                ""NomeModelo"" TEXT,
                ""DataCriacao"" TEXT,
                ""DataUltimaAtividade"" TEXT
            );

            CREATE TABLE IF NOT EXISTS ""ConversaMensagens"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""ConversationId"" INTEGER NOT NULL,
                ""Role"" TEXT NOT NULL,
                ""Content"" TEXT NOT NULL,
                ""Reasoning"" TEXT,
                ""Temperature"" REAL,
                ""ElapsedTime"" TEXT,
                ""Timestamp"" TEXT,
                FOREIGN KEY (""ConversationId"") REFERENCES ""Conversas"" (""Id"") ON DELETE CASCADE
            );

            CREATE TABLE IF NOT EXISTS ""Configuracoes"" (
                ""Chave"" TEXT PRIMARY KEY,
                ""Valor"" TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS ""Logs"" (
                ""Id"" INTEGER PRIMARY KEY AUTOINCREMENT,
                ""Timestamp"" TEXT,
                ""Level"" TEXT,
                ""Exception"" TEXT,
                ""RenderedMessage"" TEXT,
                ""Properties"" TEXT
            );
        ";

        command.ExecuteNonQuery();

        // Garante que TextoPrompt é único (necessário para o UPSERT em GetOrCreatePromptIdAsync).
        // Primeiro elimina duplicados pré-existentes (mantém o menor Id), depois cria o índice único.
        command.CommandText = @"
            DELETE FROM ""Prompts""
            WHERE ""Id"" NOT IN (
                SELECT MIN(""Id"") FROM ""Prompts"" GROUP BY ""TextoPrompt""
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ""IX_Prompts_TextoPrompt"" ON ""Prompts""(""TextoPrompt"");
        ";
        command.ExecuteNonQuery();

        // Migrações idempotentes: adicionam colunas em falta a tabelas já existentes.
        EnsureColumn(connection, "Respostas", "TokensPorSegundo", "REAL");
        EnsureColumn(connection, "Respostas", "TempoPuroMs", "REAL");
        EnsureColumn(connection, "Respostas", "TempoCargaMs", "REAL");
        EnsureColumn(connection, "Respostas", "TamanhoTokens", "INTEGER");
        EnsureColumn(connection, "Respostas", "ModeloResolvido", "TEXT");
        EnsureColumn(connection, "Respostas", "Slot1JuizNome", "TEXT");
        EnsureColumn(connection, "Respostas", "Slot2JuizNome", "TEXT");
        EnsureColumn(connection, "Respostas", "Slot1AvaliadoEm", "TEXT");
        EnsureColumn(connection, "Respostas", "Slot2AvaliadoEm", "TEXT");
    }

    private static void EnsureColumn(IDbConnection connection, string table, string column, string type)
    {
        var colunas = connection.Query<TableColumn>($"PRAGMA table_info({table});")
            .Select(c => c.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!colunas.Contains(column))
        {
            connection.Execute($"ALTER TABLE {table} ADD COLUMN {column} {type};");
        }
    }
}

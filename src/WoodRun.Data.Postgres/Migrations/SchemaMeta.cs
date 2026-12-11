using Npgsql;
using NpgsqlTypes;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Migrations;

internal sealed class SchemaMeta(PostgresConnector connector)
{
    private const string MetaKey = "schema_meta";

    public async Task<IReadOnlyList<SchemaMetaRow>?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!(await TableNamesAsync(cancellationToken)).Contains(MetaKey))
        {
            return null;
        }

        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT subsystem, last_executed, executed, pending FROM schema_meta WHERE key = $1", connection);
        command.Parameters.Add(new NpgsqlParameter { Value = MetaKey });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<SchemaMetaRow>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new SchemaMetaRow(reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1), Names(reader, 2), Names(reader, 3)));
        }

        return rows;
    }

    public async Task<IReadOnlyList<string>> TableNamesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT table_name FROM information_schema.tables WHERE table_schema = $1", connection);
        command.Parameters.Add(new NpgsqlParameter { Value = connector.Schema });
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var names = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    public Task BootstrapAsync(CancellationToken cancellationToken)
    {
        var schema = Identifier(connector.Schema);
        var sql = $"""
            BEGIN;
              DO $$
              BEGIN
                CREATE SCHEMA IF NOT EXISTS {schema} AUTHORIZATION CURRENT_USER;
                GRANT ALL ON SCHEMA {schema} TO CURRENT_USER;
              EXCEPTION WHEN insufficient_privilege THEN
              END;
              $$;
              SET SCHEMA {Literal(connector.Schema)};
              CREATE TABLE IF NOT EXISTS schema_meta (
                key            TEXT,
                subsystem      TEXT,
                last_executed  TEXT,
                executed       TEXT[],
                pending        TEXT[],
                PRIMARY KEY (key, subsystem)
              );
              CREATE TABLE IF NOT EXISTS locks (
                key    TEXT PRIMARY KEY,
                owner  TEXT,
                ttl    TIMESTAMP WITH TIME ZONE
              );
              CREATE INDEX IF NOT EXISTS locks_ttl_idx ON locks (ttl);
            COMMIT;
            """;
        return connector.ExecuteAsync(sql, cancellationToken);
    }

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        var tables = await TableNamesAsync(cancellationToken);
        var dropTables = tables.Count == 0 ? "" : $"DROP TABLE IF EXISTS {string.Join(", ", tables.Select(Identifier))} CASCADE;";
        var schema = Identifier(connector.Schema);
        var sql = $"""
            BEGIN;
              DO $$
              BEGIN
                DROP SCHEMA IF EXISTS {schema} CASCADE;
                CREATE SCHEMA IF NOT EXISTS {schema} AUTHORIZATION CURRENT_USER;
                GRANT ALL ON SCHEMA {schema} TO CURRENT_USER;
              EXCEPTION WHEN insufficient_privilege THEN
                {dropTables}
              END;
              $$;
              SET SCHEMA {Literal(connector.Schema)};
            COMMIT;
            """;
        await connector.ExecuteAsync(sql, cancellationToken);
    }

    public Task RecordAsync(string subsystem, string name, MigrationRecordState state, CancellationToken cancellationToken)
    {
        var sql = state switch
        {
            MigrationRecordState.Executed => """
                INSERT INTO schema_meta (key, subsystem, last_executed, executed) VALUES ($1, $2, $3, ARRAY[$3])
                ON CONFLICT (key, subsystem) DO UPDATE
                  SET last_executed = EXCLUDED.last_executed,
                      executed = ARRAY_APPEND(COALESCE(schema_meta.executed, ARRAY[]::TEXT[]), $3)
                """,
            MigrationRecordState.Pending => """
                INSERT INTO schema_meta (key, subsystem, pending) VALUES ($1, $2, ARRAY[$3])
                ON CONFLICT (key, subsystem) DO UPDATE
                  SET pending = ARRAY_APPEND(schema_meta.pending, $3)
                """,
            _ => """
                INSERT INTO schema_meta (key, subsystem, last_executed, executed) VALUES ($1, $2, $3, ARRAY[$3])
                ON CONFLICT (key, subsystem) DO UPDATE
                  SET last_executed = EXCLUDED.last_executed,
                      executed = ARRAY_APPEND(COALESCE(schema_meta.executed, ARRAY[]::TEXT[]), $3),
                      pending = ARRAY_REMOVE(COALESCE(schema_meta.pending, ARRAY[]::TEXT[]), $3)
                """,
        };
        return connector.ExecuteAsync(sql, cancellationToken, Text(MetaKey), Text(subsystem), Text(name));
    }

    internal static string Identifier(string name) => string.Concat("\"", name.Replace("\"", "\"\"", StringComparison.Ordinal), "\"");

    private static string Literal(string value) => string.Concat("'", value.Replace("'", "''", StringComparison.Ordinal), "'");

    private static NpgsqlParameter Text(string value) => new() { Value = value, NpgsqlDbType = NpgsqlDbType.Text };

    private static string[] Names(NpgsqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? [] : reader.GetFieldValue<string[]>(ordinal);
}

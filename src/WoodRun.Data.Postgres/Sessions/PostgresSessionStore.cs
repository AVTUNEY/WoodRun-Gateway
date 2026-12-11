using Npgsql;
using WoodRun.Core.Sessions;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Sessions;

public sealed class PostgresSessionStore(PostgresConnector connector) : ISessionStore
{
    private const string SelectSql = """
        SELECT "id"::text, "session_id", "expires", "data" FROM "sessions"
         WHERE "session_id" = $1 AND ("ttl" IS NULL OR "ttl" >= CURRENT_TIMESTAMP AT TIME ZONE 'UTC')
         LIMIT 1
        """;

    private const string InsertSql = """
        INSERT INTO "sessions" ("id", "session_id", "expires", "data", "created_at", "ttl")
             VALUES ($1::uuid, $2, $3, $4, DATE_TRUNC('second', CURRENT_TIMESTAMP AT TIME ZONE 'UTC'),
                     CURRENT_TIMESTAMP AT TIME ZONE 'UTC' + make_interval(secs => $5))
        """;

    private const string InsertMetadataSql = """
        INSERT INTO "session_metadatas" ("id", "session_id", "sid", "audience", "subject", "created_at")
             VALUES ($1::uuid, $2::uuid, $3, $4, $5, DATE_TRUNC('second', CURRENT_TIMESTAMP AT TIME ZONE 'UTC'))
        """;

    private const string ExpireSql = """
        UPDATE "sessions" SET "expires" = $2, "ttl" = CURRENT_TIMESTAMP AT TIME ZONE 'UTC' + make_interval(secs => $3)
         WHERE "id" = $1::uuid
        """;

    private const string DeleteSql = """DELETE FROM "sessions" WHERE "id" = $1::uuid""";

    private const string SelectMetadataSql = """
        SELECT "session_id"::text, "sid", "audience", "subject" FROM "session_metadatas"
         WHERE "audience" = $1 AND "subject" = $2
        """;

    public async Task<SessionRecord?> FindAsync(string sessionId, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(SelectSql, connection);
        command.Parameters.AddWithValue(sessionId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var expires = reader.IsDBNull(2) ? (long?)null : reader.GetInt32(2);
        var data = reader.IsDBNull(3) ? null : reader.GetString(3);
        return new SessionRecord(reader.GetString(0), reader.GetString(1), expires, data);
    }

    public async Task<SessionRecord> InsertAsync(string sessionId, string data, long expires, double ttl, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString();
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(InsertSql, connection);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(sessionId);
        command.Parameters.AddWithValue((int)expires);
        command.Parameters.AddWithValue(data);
        command.Parameters.AddWithValue(ttl);
        await command.ExecuteNonQueryAsync(cancellationToken);
        return new SessionRecord(id, sessionId, expires, data);
    }

    public async Task InsertMetadataAsync(SessionMetadata metadata, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(InsertMetadataSql, connection);
        command.Parameters.AddWithValue(Guid.NewGuid().ToString());
        command.Parameters.AddWithValue(metadata.SessionRowId);
        command.Parameters.AddWithValue(metadata.Sid);
        command.Parameters.AddWithValue(metadata.Audience);
        command.Parameters.AddWithValue(metadata.Subject);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task ExpireAsync(string id, long expires, double ttl, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(ExpireSql, connection);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue((int)expires);
        command.Parameters.AddWithValue(ttl);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(DeleteSql, connection);
        command.Parameters.AddWithValue(id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SessionMetadata>> FindMetadataAsync(string audience, string subject, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(SelectMetadataSql, connection);
        command.Parameters.AddWithValue(audience);
        command.Parameters.AddWithValue(subject);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<SessionMetadata>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(new SessionMetadata(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        }

        return rows;
    }
}

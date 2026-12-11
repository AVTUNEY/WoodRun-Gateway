using Npgsql;
using WoodRun.Clustering;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Host.Hosting;

internal sealed class PostgresDataPlaneRegistry(PostgresConnector connector, double purgeDelaySeconds) : IDataPlaneRegistry
{
    private const string UpsertSql = """
        INSERT INTO clustering_data_planes (id, hostname, ip, last_seen, config_hash, ttl, version, sync_status, updated_at, labels, cert_details, rpc_capabilities)
        VALUES ($1::uuid, $2, $3, TO_TIMESTAMP($4) AT TIME ZONE 'UTC', $5, CURRENT_TIMESTAMP AT TIME ZONE 'UTC' + make_interval(secs => $6),
                $7, $8, CURRENT_TIMESTAMP(0) AT TIME ZONE 'UTC', $9::jsonb, $10::jsonb, '{}')
        ON CONFLICT (id) DO UPDATE SET hostname = EXCLUDED.hostname, ip = EXCLUDED.ip, last_seen = EXCLUDED.last_seen,
                config_hash = EXCLUDED.config_hash, ttl = EXCLUDED.ttl, version = EXCLUDED.version, sync_status = EXCLUDED.sync_status,
                updated_at = EXCLUDED.updated_at, labels = EXCLUDED.labels, cert_details = EXCLUDED.cert_details, rpc_capabilities = EXCLUDED.rpc_capabilities
        """;

    public async Task RecordAsync(DataPlaneRecord record, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(record);
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(UpsertSql, connection);
        command.Parameters.AddWithValue(record.Id);
        command.Parameters.AddWithValue(record.Hostname);
        command.Parameters.AddWithValue(record.Ip);
        command.Parameters.AddWithValue((double)record.LastSeen);
        command.Parameters.AddWithValue(record.ConfigHash);
        command.Parameters.AddWithValue(purgeDelaySeconds);
        command.Parameters.AddWithValue(record.Version);
        command.Parameters.AddWithValue(record.SyncStatus);
        command.Parameters.AddWithValue(record.Labels?.ToJsonString() ?? (object)DBNull.Value);
        command.Parameters.AddWithValue(record.CertificateExpiry is { } expiry ? $$"""{"expiry_timestamp":{{expiry}}}""" : (object)DBNull.Value);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}

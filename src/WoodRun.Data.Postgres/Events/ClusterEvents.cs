using System.Globalization;
using Npgsql;
using WoodRun.Data.Postgres.Connection;

namespace WoodRun.Data.Postgres.Events;

public sealed class ClusterEvents(PostgresConnector connector, string nodeId, ClusterEventOptions options)
{
    private const int PageSize = 1000;
    private const double MinimumEventTtlInDatabase = 3600;
    private const double AtTolerance = 0.001;

    private const string InsertSql = """
        INSERT INTO cluster_events ("id", "node_id", "at", "nbf", "expire_at", "channel", "data")
        VALUES ($1::uuid, $2::uuid, CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC',
                CASE WHEN $3::int > 0 THEN CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC' + make_interval(secs => $3::int) END,
                CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC' + make_interval(secs => $4::int), $5, $6)
        """;

    private const string SelectSql = """
        SELECT "id", "node_id", "channel", "data",
               EXTRACT(EPOCH FROM "at" AT TIME ZONE 'UTC') AS "at",
               EXTRACT(EPOCH FROM "nbf" AT TIME ZONE 'UTC') AS "nbf",
               EXTRACT(EPOCH FROM CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC') AS "now"
          FROM "cluster_events"
         WHERE "at" > TO_TIMESTAMP($1) AT TIME ZONE 'UTC'
           AND "at" <= CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC'
         ORDER BY "at"
         LIMIT $2 OFFSET $3
        """;

    private const string ServerTimeSql = "SELECT EXTRACT(EPOCH FROM CURRENT_TIMESTAMP(3) AT TIME ZONE 'UTC')";

    private readonly Dictionary<string, double> _seen = new(StringComparer.Ordinal);
    private double? _currentAt;

    public string NodeId => nodeId;

    public double? ServerTime => _currentAt;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        _currentAt = await ServerTimeAsync(connection, cancellationToken);
    }

    public async Task BroadcastAsync(string channel, string data, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(InsertSql, connection);
        command.Parameters.AddWithValue(Guid.NewGuid().ToString());
        command.Parameters.AddWithValue(nodeId);
        command.Parameters.AddWithValue((int)options.PollDelay);
        command.Parameters.AddWithValue((int)Math.Max(options.PollOffset * 10, MinimumEventTtlInDatabase));
        command.Parameters.AddWithValue(channel);
        command.Parameters.AddWithValue(data);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ClusterEvent>> PollAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        _currentAt ??= await ServerTimeAsync(connection, cancellationToken);
        var minimumAt = _currentAt.Value - options.PollOffset - AtTolerance;
        var events = new List<ClusterEvent>();
        for (var page = 0; ; page++)
        {
            var (rows, now) = await PageAsync(connection, minimumAt, page, cancellationToken);
            if (rows.Count == 0)
            {
                break;
            }

            if (page == 0)
            {
                _currentAt = now;
            }

            events.AddRange(rows.Where(IsNew));
            if (rows.Count < PageSize)
            {
                break;
            }
        }

        ForgetOld(minimumAt);
        return events;
    }

    private bool IsNew(ClusterEvent row) => row.NodeId != nodeId && _seen.TryAdd(row.Id, row.At);

    private void ForgetOld(double minimumAt)
    {
        foreach (var id in _seen.Where(entry => entry.Value < minimumAt - (options.PollInterval * 2)).Select(static entry => entry.Key).ToList())
        {
            _seen.Remove(id);
        }
    }

    private static async Task<(List<ClusterEvent> Rows, double Now)> PageAsync(NpgsqlConnection connection, double minimumAt, int page, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(SelectSql, connection);
        command.Parameters.AddWithValue(minimumAt);
        command.Parameters.AddWithValue(PageSize);
        command.Parameters.AddWithValue(page * PageSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var rows = new List<ClusterEvent>();
        var now = 0d;
        while (await reader.ReadAsync(cancellationToken))
        {
            now = Number(reader.GetValue(6));
            rows.Add(new ClusterEvent(
                reader.GetGuid(0).ToString(),
                reader.GetGuid(1).ToString(),
                reader.GetString(2),
                reader.IsDBNull(3) ? "" : reader.GetString(3),
                Number(reader.GetValue(4)),
                reader.IsDBNull(5) ? null : Number(reader.GetValue(5))));
        }

        return (rows, now);
    }

    private static async Task<double> ServerTimeAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(ServerTimeSql, connection);
        return Number(await command.ExecuteScalarAsync(cancellationToken));
    }

    private static double Number(object? value) => Convert.ToDouble(value, CultureInfo.InvariantCulture);
}

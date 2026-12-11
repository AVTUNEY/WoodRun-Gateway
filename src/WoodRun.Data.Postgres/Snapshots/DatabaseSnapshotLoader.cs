using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Dao;
using WoodRun.Declarative.Loading;
using WoodRun.Declarative.Snapshots;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Snapshots;

public sealed class DatabaseSnapshotLoader(DaoRegistry daos, SchemaRegistry schemas, IReadOnlyList<string> entities, WoodRun.Schema.Vaults.VaultSetup? vaults = null)
{
    private const int PageSize = 1000;
    private const string IdField = "id";
    private const string TtlField = "ttl";
    private const string FormatVersionField = "_format_version";
    private const string FormatVersion = "3.0";
    private const string TransformField = "_transform";

    private static readonly DaoOptions _options = new() { Nulls = true };

    private readonly HashSet<string> _included = new(entities, StringComparer.Ordinal);

    public bool Includes(string entity) => _included.Contains(entity);

    public bool IncludesCacheKey(string cacheKey)
    {
        ArgumentNullException.ThrowIfNull(cacheKey);
        var separator = cacheKey.IndexOf(':', StringComparison.Ordinal);
        var entity = separator < 0 ? cacheKey : cacheKey[..separator];
        return schemas.Get(entity) is null || _included.Contains(entity);
    }

    public async Task<(DatabaseSnapshot? Snapshot, DaoError? Error)> LoadAsync(CancellationToken cancellationToken)
    {
        var tables = new Dictionary<string, IReadOnlyDictionary<string, JsonObject>>(StringComparer.Ordinal);
        double? nextExpiry = null;
        foreach (var name in entities.Where(daos.Contains))
        {
            var (rows, error) = await ReadAllAsync(daos[name], cancellationToken);
            if (error is not null)
            {
                return (null, error);
            }

            tables[name] = rows!;
            nextExpiry = Earliest(nextExpiry, rows!.Values);
        }

        var configuration = new DeclarativeConfiguration
        {
            Entities = tables,
            Meta = new JsonObject { [FormatVersionField] = FormatVersion, [TransformField] = false },
            Hash = "",
            DefaultWorkspaceId = daos.DefaultWorkspaceId,
        };
        var snapshot = ConfigSnapshotBuilder.Build(configuration, schemas, vaults);
        return (new DatabaseSnapshot(snapshot, nextExpiry is { } seconds ? TimeSpan.FromSeconds(Math.Max(seconds, 0)) : null), null);
    }

    private static async Task<(Dictionary<string, JsonObject>? Rows, DaoError? Error)> ReadAllAsync(IEntityDao dao, CancellationToken cancellationToken)
    {
        var rows = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        string? offset = null;
        do
        {
            var page = await dao.PageAsync(PageSize, offset, _options, cancellationToken);
            if (page.Error is { } error)
            {
                return (null, error);
            }

            foreach (var row in page.Value!.Entities)
            {
                rows[row[IdField]?.ToString() ?? ""] = row;
            }

            offset = page.Value.Offset;
        }
        while (offset is not null);

        return (rows, null);
    }

    private static double? Earliest(double? current, IEnumerable<JsonObject> rows)
    {
        foreach (var row in rows)
        {
            if (row[TtlField] is JsonValue ttl && ttl.GetValueKind() == JsonValueKind.Number)
            {
                var seconds = double.Parse(ttl.ToJsonString(), CultureInfo.InvariantCulture);
                current = current is { } earliest ? Math.Min(earliest, seconds) : seconds;
            }
        }

        return current;
    }
}

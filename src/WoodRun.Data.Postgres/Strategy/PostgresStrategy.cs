using System.Text.Json.Nodes;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Schema;
using WoodRun.Schema.Errors;

namespace WoodRun.Data.Postgres.Strategy;

public sealed class PostgresStrategy(PostgresConnector connector, EntitySchema schema, TimeProvider time)
{
    private readonly StrategyExecutor _executor = new(connector, TableLayout.For(schema));

    public TableLayout Layout { get; } = TableLayout.For(schema);

    public async Task<DataResult<JsonObject>> SelectAsync(JsonObject primaryKey, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var key = RowCollapse.Apply(Layout, primaryKey);
        var sql = $"SELECT {builder.SelectList()} FROM {Layout.Escaped}{builder.Where(builder.KeyCondition(Layout.PrimaryKey, key))} LIMIT 1";
        return First(await _executor.RowsAsync(builder, sql, primaryKey, null, cancellationToken));
    }

    public async Task<DataResult<JsonObject>> SelectByFieldAsync(string field, JsonNode? value, StrategyOptions options, CancellationToken cancellationToken)
    {
        var (columns, filter) = Unique(field, value);
        var builder = new SqlCommandBuilder(Layout, options);
        var sql = $"SELECT {builder.SelectList()} FROM {Layout.Escaped}{builder.Where(builder.KeyCondition(columns, filter))} LIMIT 1";
        return First(await _executor.RowsAsync(builder, sql, new JsonObject { [field] = value?.DeepClone() }, null, cancellationToken));
    }

    public async Task<DataResult<JsonObject>> InsertAsync(JsonObject entity, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var row = RowCollapse.Apply(Layout, entity);
        var (columns, values) = InsertValues(builder, row, options, isUpdate: false);
        var sql = $"INSERT INTO {Layout.Escaped} ({columns}) VALUES ({values}) RETURNING {builder.SelectList()}";
        return First(await _executor.RowsAsync(builder, sql, null, entity, cancellationToken));
    }

    public async Task<DataResult<JsonObject>> UpsertAsync(JsonObject primaryKey, JsonObject entity, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var row = RowCollapse.Apply(Layout, entity, primaryKey);
        var (columns, values) = InsertValues(builder, row, options, isUpdate: false);
        var conflict = string.Join(", ", Layout.PrimaryKey.Select(static column => column.Escaped));
        var sql = $"INSERT INTO {Layout.Escaped} ({columns}) VALUES ({values}) ON CONFLICT ({conflict}) DO UPDATE SET {Excluded()} RETURNING {builder.SelectList()}";
        return OrNotFound(First(await _executor.RowsAsync(builder, sql, primaryKey, entity, cancellationToken)), DaoError.NotFound(primaryKey));
    }

    public async Task<DataResult<JsonObject>> UpsertByFieldAsync(string field, JsonNode? value, JsonObject entity, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var row = RowCollapse.Apply(Layout, entity, new JsonObject { [field] = value?.DeepClone() });
        var (columns, values) = InsertValues(builder, row, options, isUpdate: false);
        var sql = $"INSERT INTO {Layout.Escaped} ({columns}) VALUES ({values}) ON CONFLICT ({ConflictList(field)}) DO UPDATE SET {Excluded()} RETURNING {builder.SelectList()}";
        var filter = new JsonObject { [field] = value?.DeepClone() };
        return OrNotFound(First(await _executor.RowsAsync(builder, sql, filter, entity, cancellationToken)), DaoError.NotFoundByField(filter));
    }

    public async Task<DataResult<JsonObject>> UpdateAsync(JsonObject primaryKey, JsonObject entity, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var row = RowCollapse.Apply(Layout, entity);
        var set = UpdateSet(builder, row, options);
        var sql = $"UPDATE {Layout.Escaped} SET {set}{builder.Where(builder.KeyCondition(Layout.PrimaryKey, RowCollapse.Apply(Layout, primaryKey)))} RETURNING {builder.SelectList()}";
        return OrNotFound(First(await _executor.RowsAsync(builder, sql, primaryKey, entity, cancellationToken)), DaoError.NotFound(primaryKey));
    }

    public async Task<DataResult<JsonObject>> UpdateByFieldAsync(string field, JsonNode? value, JsonObject entity, StrategyOptions options, CancellationToken cancellationToken)
    {
        var (columns, filter) = Unique(field, value);
        var builder = new SqlCommandBuilder(Layout, options);
        var set = UpdateSet(builder, RowCollapse.Apply(Layout, entity), options);
        var sql = $"UPDATE {Layout.Escaped} SET {set}{builder.Where(builder.KeyCondition(columns, filter))} RETURNING {builder.SelectList()}";
        var notFound = DaoError.NotFoundByField(new JsonObject { [field] = value?.DeepClone() });
        return OrNotFound(First(await _executor.RowsAsync(builder, sql, new JsonObject { [field] = value?.DeepClone() }, entity, cancellationToken)), notFound);
    }

    public async Task<DataResult<bool>> DeleteAsync(JsonObject primaryKey, StrategyOptions options, CancellationToken cancellationToken)
    {
        var builder = new SqlCommandBuilder(Layout, options);
        var sql = $"DELETE FROM {Layout.Escaped}{builder.Where(builder.KeyCondition(Layout.PrimaryKey, RowCollapse.Apply(Layout, primaryKey)))}";
        var result = await _executor.AffectedAsync(builder, sql, primaryKey, cancellationToken);
        return result.Error is { } error ? DataResults.Fail<bool>(error) : DataResults.Ok<bool>(result.Value > 0);
    }

    public async Task<DataResult<bool>> DeleteByFieldAsync(string field, JsonNode? value, StrategyOptions options, CancellationToken cancellationToken)
    {
        var (columns, filter) = Unique(field, value);
        var builder = new SqlCommandBuilder(Layout, options);
        var sql = $"DELETE FROM {Layout.Escaped}{builder.Where(builder.KeyCondition(columns, filter))}";
        var result = await _executor.AffectedAsync(builder, sql, new JsonObject { [field] = value?.DeepClone() }, cancellationToken);
        return result.Error is { } error ? DataResults.Fail<bool>(error) : DataResults.Ok<bool>(result.Value > 0);
    }

    public Task<DataResult<StrategyPage>> PageAsync(PageRequest request, StrategyOptions options, CancellationToken cancellationToken) =>
        new StrategyPager(Layout, _executor).PageAsync(request, options, cancellationToken);

    public async Task TruncateAsync(CancellationToken cancellationToken) =>
        await connector.ExecuteAsync($"TRUNCATE {Layout.Escaped} RESTART IDENTITY CASCADE", cancellationToken);

    private (string Columns, string Values) InsertValues(SqlCommandBuilder builder, JsonObject row, StrategyOptions options, bool isUpdate)
    {
        var columns = Layout.Columns.Select(static column => column.Escaped).ToList();
        var values = Layout.Columns.Select(column => builder.Bind(row[column.Name], column.Kind)).ToList();
        if (Layout.HasCompositeCacheKey)
        {
            columns.Add(SqlText.Identifier(TableLayout.CacheKeyColumn));
            values.Add(builder.Bind(row[TableLayout.CacheKeyColumn], ColumnKind.Text));
        }

        if (Layout.IsWorkspaceable)
        {
            columns.Add(SqlText.Identifier(TableLayout.WorkspaceColumn));
            values.Add(builder.Bind(options.WorkspaceId, ColumnKind.Uuid));
        }

        if (Layout.HasTtl)
        {
            columns.Add(SqlText.Identifier(TableLayout.TtlColumn));
            values.Add(builder.Bind(options.SkipTtl ? row[TableLayout.TtlColumn] : TtlValue.For(schema, row, options.Ttl, isUpdate, time), ColumnKind.Timestamp));
        }

        return (string.Join(", ", columns), string.Join(", ", values));
    }

    private string UpdateSet(SqlCommandBuilder builder, JsonObject row, StrategyOptions options)
    {
        var assignments = Layout.Columns.Where(static column => !column.IsPrimaryKey)
            .Select(column => Assign(builder, row, column.Name, column.Kind)).ToList();
        if (Layout.HasCompositeCacheKey)
        {
            assignments.Add(Assign(builder, row, TableLayout.CacheKeyColumn, ColumnKind.Text));
        }

        if (Layout.IsWorkspaceable && options.WorkspaceId is { } workspace)
        {
            assignments.Add(string.Concat(SqlText.Identifier(TableLayout.WorkspaceColumn), " = ", builder.Bind(workspace, ColumnKind.Uuid)));
        }

        if (Layout.HasTtl && options.Ttl is not null)
        {
            assignments.Add(string.Concat(SqlText.Identifier(TableLayout.TtlColumn), " = ", builder.Bind(TtlValue.For(schema, row, options.Ttl, true, time), ColumnKind.Timestamp)));
        }

        return string.Join(", ", assignments);
    }

    private static string Assign(SqlCommandBuilder builder, JsonObject row, string column, ColumnKind kind)
    {
        var escaped = SqlText.Identifier(column);
        return row.TryGetPropertyValue(column, out var value)
            ? string.Concat(escaped, " = ", builder.Bind(value, kind))
            : string.Concat(escaped, " = ", escaped);
    }

    private string Excluded()
    {
        var names = Layout.Columns.Where(static column => !column.IsPrimaryKey).Select(static column => column.Name).ToList();
        names.AddRange(ExtraColumns());
        return string.Join(", ", names.Select(static name => string.Concat(SqlText.Identifier(name), " = EXCLUDED.", SqlText.Identifier(name))));
    }

    private IEnumerable<string> ExtraColumns()
    {
        if (Layout.HasCompositeCacheKey)
        {
            yield return TableLayout.CacheKeyColumn;
        }

        if (Layout.IsWorkspaceable)
        {
            yield return TableLayout.WorkspaceColumn;
        }

        if (Layout.HasTtl)
        {
            yield return TableLayout.TtlColumn;
        }
    }

    private string ConflictList(string field)
    {
        var columns = Layout.UniqueLookups.Where(column => column.FieldName == field).ToList();
        var endpointKey = columns.Any(static column => column.IsEndpointKey);
        var key = Layout.HasCompositeCacheKey && !endpointKey
            ? SqlText.Identifier(TableLayout.CacheKeyColumn)
            : string.Join(", ", columns.Select(static column => column.Escaped));
        var useWorkspace = Layout.IsWorkspaceable && !columns.Any(static column => column.IsUniqueAcrossWorkspaces);
        return useWorkspace ? string.Concat(SqlText.Identifier(TableLayout.WorkspaceColumn), ", ", key) : key;
    }

    private (IReadOnlyList<TableColumn> Columns, JsonObject Filter) Unique(string field, JsonNode? value)
    {
        var columns = Layout.UniqueLookups.Where(column => column.FieldName == field).ToList();
        return (columns, RowCollapse.Apply(Layout, new JsonObject { [field] = value?.DeepClone() }));
    }

    private static DataResult<JsonObject> First(DataResult<List<JsonObject>> result) =>
        result.Error is { } error ? DataResults.Fail<JsonObject>(error) : DataResults.Ok<JsonObject>(result.Value!.FirstOrDefault());

    private static DataResult<JsonObject> OrNotFound(DataResult<JsonObject> result, DaoError notFound) =>
        result.Error is null && result.Value is null ? DataResults.Fail<JsonObject>(notFound) : result;
}

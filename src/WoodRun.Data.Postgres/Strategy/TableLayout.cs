using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Data.Postgres.Strategy;

public sealed class TableLayout
{
    public const string CacheKeyColumn = "cache_key";
    public const string WorkspaceColumn = "ws_id";
    public const string TtlColumn = "ttl";
    public const string TagsField = "tags";

    private TableLayout(EntitySchema schema, IReadOnlyList<TableColumn> columns)
    {
        Schema = schema;
        Columns = columns;
        TableName = schema.Definition.TableName ?? schema.Name ?? "";
        HasTtl = schema.Definition.Ttl;
        HasTags = schema.FieldsByName.ContainsKey(TagsField);
        IsWorkspaceable = schema.Definition.Workspaceable;
        HasCompositeCacheKey = schema.Definition.CacheKey is { Count: > 1 };
        PrimaryKey = [.. schema.PrimaryKey.Select(key => columns.First(column => column.FieldName == key && column.IsPrimaryKey))];
        Foreign = columns.Where(static column => column.Entity is not null).GroupBy(static column => column.Entity!)
            .ToDictionary(static group => group.Key, static group => (IReadOnlyList<TableColumn>)[.. group], StringComparer.Ordinal);
        UniqueLookups = UniqueColumns(schema, columns, HasCompositeCacheKey);
    }

    public EntitySchema Schema { get; }

    public string TableName { get; }

    public string Escaped => SqlText.Identifier(TableName);

    public IReadOnlyList<TableColumn> Columns { get; }

    public IReadOnlyList<TableColumn> PrimaryKey { get; }

    public IReadOnlyDictionary<string, IReadOnlyList<TableColumn>> Foreign { get; }

    public IReadOnlyList<TableColumn> UniqueLookups { get; }

    public bool HasTtl { get; }

    public bool HasTags { get; }

    public bool IsWorkspaceable { get; }

    public bool HasCompositeCacheKey { get; }

    public ColumnKind? KindOf(string column) => Columns.FirstOrDefault(entry => entry.Name == column)?.Kind;

    public static TableLayout For(EntitySchema schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        var columns = new List<TableColumn>();
        foreach (var field in schema.Fields.Where(static field => !field.Transient))
        {
            var isPrimaryKey = schema.PrimaryKey.Contains(field.Name);
            if (field.Type == FieldType.Foreign && schema.Registry.Get(field.Reference ?? "") is { } foreign)
            {
                columns.AddRange(ForeignColumns(schema, field, foreign, isPrimaryKey));
                continue;
            }

            columns.Add(new TableColumn(field.Name, ColumnKinds.For(field))
            {
                IsPrimaryKey = isPrimaryKey,
                IsUnique = field.Unique,
                IsUniqueAcrossWorkspaces = field.UniqueAcrossWorkspaces,
                IsEndpointKey = schema.Definition.EndpointKey == field.Name,
            });
        }

        return new TableLayout(schema, columns);
    }

    private static IEnumerable<TableColumn> ForeignColumns(EntitySchema schema, FieldDefinition field, EntitySchema foreign, bool isPrimaryKey)
    {
        foreach (var key in foreign.PrimaryKey)
        {
            var target = foreign.FieldsByName[key];
            yield return new TableColumn(string.Concat(field.Name, "_", key), ColumnKinds.For(target))
            {
                Entity = field.Name,
                ForeignField = key,
                IsPrimaryKey = isPrimaryKey,
                IsUnique = field.Unique,
                IsUniqueAcrossWorkspaces = target.UniqueAcrossWorkspaces,
                IsEndpointKey = schema.Definition.EndpointKey == field.Name,
            };
        }
    }

    private static List<TableColumn> UniqueColumns(EntitySchema schema, IReadOnlyList<TableColumn> columns, bool hasCompositeCacheKey)
    {
        var composite = schema.PrimaryKey.Count > 1;
        var unique = columns.Where(column =>
            (!column.IsPrimaryKey || composite)
            && ((column.Entity is not null && !composite) || column.IsUnique || (column.IsEndpointKey && !column.IsUnique))).ToList();
        if (hasCompositeCacheKey)
        {
            unique.Add(new TableColumn(CacheKeyColumn, ColumnKind.Text));
        }

        return unique;
    }
}

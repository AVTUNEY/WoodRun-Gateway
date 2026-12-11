using System.Text.Json.Nodes;
using Npgsql;

namespace WoodRun.Data.Postgres.Strategy;

internal sealed class SqlCommandBuilder(TableLayout layout, StrategyOptions options)
{
    private const string TtlCondition = "(\"ttl\" IS NULL OR \"ttl\" >= CURRENT_TIMESTAMP AT TIME ZONE 'UTC')";
    private const string RemainingTtl = "FLOOR(EXTRACT(EPOCH FROM (\"ttl\" AT TIME ZONE 'UTC' - CURRENT_TIMESTAMP AT TIME ZONE 'UTC'))) AS \"ttl\"";
    private const string AbsoluteTtl = "FLOOR(EXTRACT(EPOCH FROM (\"ttl\" AT TIME ZONE 'UTC'))) AS \"ttl\"";

    public List<NpgsqlParameter> Parameters { get; } = [];

    public string Bind(JsonNode? value, ColumnKind kind)
    {
        Parameters.Add(ParameterValues.Create(value, kind));
        return SqlText.Placeholder(Parameters.Count, kind);
    }

    public string SelectList()
    {
        var expressions = layout.Columns.Select(static column => column.SelectExpression).ToList();
        if (layout.IsWorkspaceable)
        {
            expressions.Add(SqlText.Identifier(TableLayout.WorkspaceColumn));
        }

        if (layout.HasTtl)
        {
            expressions.Add(options.Export ? AbsoluteTtl : RemainingTtl);
        }

        return string.Join(", ", expressions);
    }

    public string Where(params string?[] conditions)
    {
        var all = conditions.Where(static condition => condition is not null).Cast<string>().ToList();
        if (layout.HasTtl && !options.SkipTtl)
        {
            all.Add(TtlCondition);
        }

        if (WorkspaceCondition() is { } workspace)
        {
            all.Add(workspace);
        }

        return all.Count == 0 ? "" : " WHERE " + string.Join(" AND ", all);
    }

    public string KeyCondition(IReadOnlyList<TableColumn> columns, JsonObject values, string comparison = "=") =>
        string.Concat("(", string.Join(", ", columns.Select(static column => column.Escaped)), ") ", comparison, " (",
            string.Join(", ", columns.Select(column => Bind(values[column.Name], column.Kind))), ")");

    public string OrderByPrimaryKey() => string.Join(", ", layout.PrimaryKey.Select(static column => column.Escaped));

    public NpgsqlCommand Build(NpgsqlConnection connection, string sql)
    {
        var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(Parameters.ToArray());
        return command;
    }

    private string? WorkspaceCondition() => layout.IsWorkspaceable && options.WorkspaceId is { } workspace
        ? string.Concat("(\"ws_id\" = ", Bind(workspace, ColumnKind.Uuid), ")")
        : null;
}

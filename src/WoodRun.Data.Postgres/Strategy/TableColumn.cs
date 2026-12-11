namespace WoodRun.Data.Postgres.Strategy;

public sealed record TableColumn(string Name, ColumnKind Kind)
{
    public string? Entity { get; init; }

    public string? ForeignField { get; init; }

    public bool IsPrimaryKey { get; init; }

    public bool IsUnique { get; init; }

    public bool IsUniqueAcrossWorkspaces { get; init; }

    public bool IsEndpointKey { get; init; }

    public string FieldName => Entity ?? Name;

    public string Escaped => SqlText.Identifier(Name);

    public string SelectExpression => Kind == ColumnKind.Timestamp
        ? string.Concat("EXTRACT(EPOCH FROM ", Escaped, " AT TIME ZONE 'UTC') AS ", Escaped)
        : Escaped;
}

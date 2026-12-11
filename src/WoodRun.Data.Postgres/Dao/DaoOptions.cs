namespace WoodRun.Data.Postgres.Dao;

public sealed record DaoOptions
{
    public const int DefaultPageSize = 100;
    public const int DefaultMaxPageSize = 1000;

    public static DaoOptions Default { get; } = new();

    public bool Nulls { get; init; }

    public string? WorkspaceId { get; init; }

    public bool AllWorkspaces { get; init; }

    public double? Ttl { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public string? TagsCondition { get; init; }

    public bool ShowWorkspaceId { get; init; }

    public bool HideShorthands { get; init; }

    public int PageSize { get; init; } = DefaultPageSize;

    public int MaxPageSize { get; init; } = DefaultMaxPageSize;

    public bool Export { get; init; }

    public bool SkipTtl { get; init; }

    public bool Transform { get; init; } = true;
}

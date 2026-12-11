namespace WoodRun.Data.Postgres.Strategy;

public sealed record StrategyOptions
{
    public string? WorkspaceId { get; init; }

    public double? Ttl { get; init; }

    public bool SkipTtl { get; init; }

    public bool Export { get; init; }
}

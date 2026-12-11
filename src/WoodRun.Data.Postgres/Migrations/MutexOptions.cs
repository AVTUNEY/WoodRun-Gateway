namespace WoodRun.Data.Postgres.Migrations;

public sealed record MutexOptions
{
    public double? TtlSeconds { get; init; }

    public string? Owner { get; init; }

    public bool NoWait { get; init; }

    public bool NoCleanup { get; init; }
}

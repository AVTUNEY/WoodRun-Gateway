namespace WoodRun.Data.Postgres.Sync;

public sealed record DatabaseSyncOptions
{
    public static readonly TimeSpan DefaultDebounce = TimeSpan.FromMilliseconds(50);

    public TimeSpan PollInterval { get; init; } = TimeSpan.FromSeconds(5);

    public TimeSpan? CleanupInterval { get; init; } = TimeSpan.FromSeconds(300);

    public TimeSpan Debounce { get; init; } = DefaultDebounce;
}

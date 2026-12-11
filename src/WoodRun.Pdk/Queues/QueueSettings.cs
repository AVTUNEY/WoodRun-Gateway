namespace WoodRun.Pdk.Queues;

public sealed record QueueSettings
{
    public int MaxBatchSize { get; init; } = 1;

    public double MaxCoalescingDelay { get; init; } = 1;

    public int MaxEntries { get; init; } = 10000;

    public long? MaxBytes { get; init; }

    public double MaxRetryTime { get; init; } = 60;

    public double InitialRetryDelay { get; init; } = 0.01;

    public double MaxRetryDelay { get; init; } = 60;

    public int ConcurrencyLimit { get; init; } = 1;
}

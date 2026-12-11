namespace WoodRun.Pdk.Queues;

public delegate ValueTask<string?> BatchHandler<T>(IReadOnlyList<T> entries, CancellationToken cancellationToken);

using System.Collections.Concurrent;

namespace WoodRun.Pdk.Redis;

public sealed class RedisPool
{
    private const int MaxIdle = 100;

    private readonly ConcurrentDictionary<string, ConcurrentBag<RedisConnection>> _idle = new(StringComparer.Ordinal);

    private readonly AsyncLocal<Timing.PluginOperations?>? _activeOperations;

    public RedisPool() { }

    internal RedisPool(AsyncLocal<Timing.PluginOperations?> activeOperations) => _activeOperations = activeOperations;

    public Task<T> UseAsync<T>(RedisSettings settings, Func<RedisConnection, Task<T>> work, CancellationToken cancellationToken) =>
        _activeOperations?.Value is { } operations ? MeasureAsync(operations, settings, work, cancellationToken) : ExecuteAsync(settings, work, cancellationToken);

    private async Task<T> MeasureAsync<T>(Timing.PluginOperations operations, RedisSettings settings, Func<RedisConnection, Task<T>> work, CancellationToken cancellationToken)
    {
        var peer = Timing.NetworkPeer.Socket(settings.Host ?? "localhost", settings.Port, false, "redis");
        using var scope = operations.SetPeer(peer);
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            return await ExecuteAsync(settings, work, cancellationToken);
        }
        finally
        {
            operations.Complete(peer, null, started);
        }
    }

    private async Task<T> ExecuteAsync<T>(RedisSettings settings, Func<RedisConnection, Task<T>> work, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(work);
        var bag = _idle.GetOrAdd(settings.PoolKey, static _ => []);
        var connection = bag.TryTake(out var idle) ? idle : await RedisConnection.OpenAsync(settings, cancellationToken);
        try
        {
            var result = await work(connection);
            if (bag.Count < MaxIdle)
            {
                bag.Add(connection);
                connection = null;
            }

            return result;
        }
        finally
        {
            if (connection is not null)
            {
                await connection.DisposeAsync();
            }
        }
    }
}

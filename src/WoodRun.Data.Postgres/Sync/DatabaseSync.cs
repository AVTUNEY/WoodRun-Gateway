using Npgsql;
using WoodRun.Core.Snapshots;
using WoodRun.Data.Postgres.Events;

namespace WoodRun.Data.Postgres.Sync;

public sealed class DatabaseSync(DatabaseSyncParts parts, ConfigSnapshotStore snapshots, DatabaseSyncOptions options, TimeProvider time, Action<string> warn) : IAsyncDisposable
{
    private readonly CancellationTokenSource _stopping = new();
    private readonly SyncSchedule _schedule = new(time, options);
    private Task? _loop;

    public const string PostHealthChannel = "balancer:post_health";

    public long Rebuilds { get; private set; }

    public Action<ClusterEvent>? OnNodeEvent { get; init; }

    public Action? OnRebuilt { get; init; }

    public void Start(TimeSpan? firstExpiry)
    {
        _schedule.ExpireIn(firstExpiry);
        _loop = Task.Run(() => RunAsync(_stopping.Token));
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        if (_loop is not null)
        {
            await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await StepAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is NpgsqlException or TimeoutException or InvalidOperationException)
            {
                warn($"database synchronization failed: {exception.Message}");
                await Task.Delay(options.PollInterval, time, cancellationToken);
            }
        }
    }

    private async Task StepAsync(CancellationToken cancellationToken)
    {
        var changes = await ChangeReader.ReadAsync(parts.Changes, _schedule.UntilNextDue(), options.Debounce, time, cancellationToken);
        var rebuild = changes.Any(change => parts.Loader.Includes(change.Entity));
        foreach (var change in changes)
        {
            foreach (var (channel, data) in ChangeEvents.For(change, parts.Daos))
            {
                await parts.Events.BroadcastAsync(channel, data, cancellationToken);
            }
        }

        if (_schedule.PollDue())
        {
            rebuild |= await PollAsync(cancellationToken);
        }

        if (_schedule.CleanupDue() && parts.Cleanup is { } cleanup)
        {
            await cleanup.RunAsync(cancellationToken);
        }

        if (rebuild || _schedule.RebuildDue())
        {
            await RebuildAsync(cancellationToken);
        }
    }

    private async Task<bool> PollAsync(CancellationToken cancellationToken)
    {
        var events = await parts.Events.PollAsync(cancellationToken);
        var serverTime = parts.Events.ServerTime ?? 0;
        var now = false;
        foreach (var clusterEvent in events)
        {
            if (clusterEvent.Channel == PostHealthChannel)
            {
                OnNodeEvent?.Invoke(clusterEvent);
            }
            else if (clusterEvent.Channel == ChangeEvents.InvalidationsChannel && !parts.Loader.IncludesCacheKey(clusterEvent.Data))
            {
                continue;
            }
            else if (clusterEvent.NotBefore is { } notBefore && notBefore > serverTime)
            {
                _schedule.RebuildIn(TimeSpan.FromSeconds(notBefore - serverTime));
            }
            else
            {
                now = true;
            }
        }

        return now;
    }

    private async Task RebuildAsync(CancellationToken cancellationToken)
    {
        var (loaded, error) = await parts.Loader.LoadAsync(cancellationToken);
        if (loaded is null)
        {
            warn($"could not rebuild the configuration from the database: {error?.Message}");
            return;
        }

        snapshots.Swap(loaded.Snapshot);
        _schedule.ExpireIn(loaded.NextExpiry);
        Rebuilds++;
        OnRebuilt?.Invoke();
    }
}

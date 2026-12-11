namespace WoodRun.Data.Postgres.Sync;

internal sealed class SyncSchedule(TimeProvider time, DatabaseSyncOptions options)
{
    private DateTimeOffset _nextPoll = time.GetUtcNow() + options.PollInterval;
    private DateTimeOffset? _nextCleanup = time.GetUtcNow() + options.CleanupInterval;
    private DateTimeOffset? _nextRebuild;

    public TimeSpan UntilNextDue()
    {
        var next = _nextPoll;
        if (_nextCleanup is { } cleanup && cleanup < next)
        {
            next = cleanup;
        }

        if (_nextRebuild is { } rebuild && rebuild < next)
        {
            next = rebuild;
        }

        return next - time.GetUtcNow();
    }

    public void ExpireIn(TimeSpan? delay)
    {
        if (delay is { } value)
        {
            RebuildIn(value);
        }
    }

    public void RebuildIn(TimeSpan delay)
    {
        var at = time.GetUtcNow() + delay;
        if (_nextRebuild is not { } current || at < current)
        {
            _nextRebuild = at;
        }
    }

    public bool PollDue() => Due(ref _nextPoll, options.PollInterval);

    public bool CleanupDue()
    {
        if (_nextCleanup is not { } cleanup || options.CleanupInterval is not { } interval || cleanup > time.GetUtcNow())
        {
            return false;
        }

        _nextCleanup = time.GetUtcNow() + interval;
        return true;
    }

    public bool RebuildDue()
    {
        if (_nextRebuild is not { } rebuild || rebuild > time.GetUtcNow())
        {
            return false;
        }

        _nextRebuild = null;
        return true;
    }

    private bool Due(ref DateTimeOffset next, TimeSpan interval)
    {
        if (next > time.GetUtcNow())
        {
            return false;
        }

        next = time.GetUtcNow() + interval;
        return true;
    }
}

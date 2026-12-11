namespace WoodRun.Core.Snapshots;

public sealed class ConfigSnapshotStore(ConfigSnapshot initial)
{
    private ConfigSnapshot _current = initial ?? throw new ArgumentNullException(nameof(initial));

    public ConfigSnapshot Current => Volatile.Read(ref _current);

    public ConfigSnapshot Swap(ConfigSnapshot next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return Interlocked.Exchange(ref _current, next);
    }
}

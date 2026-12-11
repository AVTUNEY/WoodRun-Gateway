namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionClock(long seconds) : TimeProvider
{
    private const long MillisecondsPerSecond = 1000;

    private long _milliseconds = seconds * MillisecondsPerSecond;

    public long Seconds => Interlocked.Read(ref _milliseconds) / MillisecondsPerSecond;

    public void Advance(TimeSpan duration) => Interlocked.Add(ref _milliseconds, (long)duration.TotalMilliseconds);

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeMilliseconds(Interlocked.Read(ref _milliseconds));
}

namespace WoodRun.Plugins.Auth.Tests.Support;

internal sealed class HmacFixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

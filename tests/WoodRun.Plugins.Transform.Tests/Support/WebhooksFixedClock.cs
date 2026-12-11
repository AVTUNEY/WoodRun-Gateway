namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class WebhooksFixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

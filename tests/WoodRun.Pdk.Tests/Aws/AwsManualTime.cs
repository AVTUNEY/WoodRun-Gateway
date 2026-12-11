namespace WoodRun.Pdk.Tests.Aws;

internal sealed class AwsManualTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

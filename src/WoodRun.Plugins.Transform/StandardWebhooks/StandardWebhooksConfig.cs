namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal sealed record StandardWebhooksConfig
{
    public required string SecretV1 { get; init; }

    public long ToleranceSecond { get; init; } = StandardWebhooksSchema.DefaultToleranceSecond;
}

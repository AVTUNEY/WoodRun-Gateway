namespace WoodRun.Plugins.Traffic.BotDetection;

internal sealed record BotDetectionConfig
{
    public IReadOnlyList<string>? Allow { get; init; }

    public IReadOnlyList<string>? Deny { get; init; }
}

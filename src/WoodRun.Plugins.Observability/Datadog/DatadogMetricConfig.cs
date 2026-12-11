namespace WoodRun.Plugins.Observability.Datadog;

internal sealed record DatadogMetricConfig
{
    public required string Name { get; init; }

    public required string StatType { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public double? SampleRate { get; init; }

    public string? ConsumerIdentifier { get; init; }
}

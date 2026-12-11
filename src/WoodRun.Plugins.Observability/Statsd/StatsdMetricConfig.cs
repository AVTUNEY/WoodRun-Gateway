namespace WoodRun.Plugins.Observability.Statsd;

internal sealed record StatsdMetricConfig
{
    public required string Name { get; init; }

    public required string StatType { get; init; }

    public double? SampleRate { get; init; }

    public string? ConsumerIdentifier { get; init; }

    public string? ServiceIdentifier { get; init; }

    public string? WorkspaceIdentifier { get; init; }
}

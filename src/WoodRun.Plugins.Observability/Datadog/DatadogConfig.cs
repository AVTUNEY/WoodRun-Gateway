using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Observability.Datadog;

internal sealed record DatadogConfig
{
    public string? Host { get; init; } = DatadogSchema.DefaultHost;

    public int? Port { get; init; } = DatadogSchema.DefaultPort;

    public string? Prefix { get; init; } = DatadogSchema.DefaultPrefix;

    public string? ServiceNameTag { get; init; } = DatadogTags.ServiceName;

    public string? StatusTag { get; init; } = DatadogTags.Status;

    public string? ConsumerTag { get; init; } = DatadogTags.Consumer;

    public int? RetryCount { get; init; }

    public int? QueueSize { get; init; }

    public double? FlushTimeout { get; init; }

    public QueueSettings Queue { get; init; } = new();

    public IReadOnlyList<DatadogMetricConfig>? Metrics { get; init; }
}

using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed record StatsdConfig
{
    public string? Host { get; init; } = StatsdSchema.DefaultHost;

    public int? Port { get; init; } = StatsdSchema.DefaultPort;

    public string? Prefix { get; init; } = StatsdSchema.DefaultPrefix;

    public IReadOnlyList<StatsdMetricConfig>? Metrics { get; init; }

    public IReadOnlyList<string>? AllowStatusCodes { get; init; }

    public double UdpPacketSize { get; init; }

    public bool UseTcp { get; init; }

    public bool HostnameInPrefix { get; init; }

    public string ConsumerIdentifierDefault { get; init; } = ConsumerIdentifiers.CustomId;

    public string ServiceIdentifierDefault { get; init; } = StatsdIdentifiers.ServiceNameOrHost;

    public string WorkspaceIdentifierDefault { get; init; } = StatsdIdentifiers.WorkspaceId;

    public int? RetryCount { get; init; }

    public int? QueueSize { get; init; }

    public double? FlushTimeout { get; init; }

    public string? TagStyle { get; init; }

    public QueueSettings Queue { get; init; } = new();
}

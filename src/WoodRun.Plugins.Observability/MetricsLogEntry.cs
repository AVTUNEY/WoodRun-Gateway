namespace WoodRun.Plugins.Observability;

internal sealed record MetricsLogEntry
{
    public MetricsService? Service { get; init; }

    public MetricsRoute? Route { get; init; }

    public MetricsConsumer? Consumer { get; init; }

    public required string WorkspaceId { get; init; }

    public bool HasRequest { get; init; }

    public bool HasResponse { get; init; }

    public bool HasLatencies { get; init; }

    public double? Status { get; init; }

    public double? RequestSize { get; init; }

    public double? ResponseSize { get; init; }

    public double? RequestLatency { get; init; }

    public double? ProxyLatency { get; init; }

    public double? GatewayLatency { get; init; }
}

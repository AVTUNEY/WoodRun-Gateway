using WoodRun.Pdk.Queues;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed record OpenTelemetryConfig
{
    public string? TracesEndpoint { get; init; }

    public string? LogsEndpoint { get; init; }

    public IReadOnlyDictionary<string, string>? Headers { get; init; }

    public IReadOnlyDictionary<string, string>? ResourceAttributes { get; init; }

    public QueueSettings Queue { get; init; } = new();

    public double ConnectTimeout { get; init; } = 1000;

    public double SendTimeout { get; init; } = 5000;

    public double ReadTimeout { get; init; } = 5000;

    public string? HttpResponseHeaderForTraceid { get; init; }

    public string? HeaderType { get; init; } = TraceFormats.Preserve;

    public double? SamplingRate { get; init; }

    public PropagationSettings Propagation { get; init; } = new();
}

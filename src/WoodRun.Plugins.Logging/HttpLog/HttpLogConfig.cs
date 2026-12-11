using WoodRun.Pdk.Queues;

namespace WoodRun.Plugins.Logging.HttpLog;

internal sealed record HttpLogConfig
{
    public required string HttpEndpoint { get; init; }

    public string Method { get; init; } = "POST";

    public string ContentType { get; init; } = "application/json";

    public double Timeout { get; init; } = 10000;

    public double Keepalive { get; init; } = 60000;

    public int? RetryCount { get; init; }

    public int? QueueSize { get; init; }

    public double? FlushTimeout { get; init; }

    public IReadOnlyDictionary<string, string>? Headers { get; init; }

    public QueueSettings Queue { get; init; } = new();
}

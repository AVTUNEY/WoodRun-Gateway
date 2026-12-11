namespace WoodRun.Plugins.Logging.TcpLog;

internal sealed record TcpLogConfig
{
    public required string Host { get; init; }

    public required int Port { get; init; }

    public double Timeout { get; init; } = 10000;

    public double Keepalive { get; init; } = 60000;

    public bool Tls { get; init; }

    public string? TlsSni { get; init; }
}

namespace WoodRun.Plugins.Logging.UdpLog;

internal sealed record UdpLogConfig
{
    public required string Host { get; init; }

    public required int Port { get; init; }

    public double Timeout { get; init; } = 10000;
}

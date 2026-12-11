using System.Net.Sockets;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed class StatsdBatchSender(StatsdConfig config, string prefix, string hostname, MetricDatagramSockets sockets, Pdk.Plugins.PluginServices services, ILogger logger)
{
    private const string TcpConnect = "connect";
    private const string UdpConnect = "setpeername";

    private readonly StatsdMetricWriter _writer = new(config, hostname);

    public async ValueTask<string?> SendAsync(IReadOnlyList<MetricsLogEntry> entries, CancellationToken cancellationToken)
    {
        if (PeerArguments.Check(config.UseTcp ? TcpConnect : UdpConnect, config.Host, config.Port) is { } argumentError)
        {
            return argumentError;
        }

        var host = config.Host!;
        var port = config.Port!.Value;
        using var peer = services.ObserveSocketPeer(host, port, datagram: !config.UseTcp);
        return config.UseTcp ? await SendTcpAsync(host, port, entries) : SendUdp(host, port, entries);
    }

    private string? SendUdp(string host, int port, IReadOnlyList<MetricsLogEntry> entries)
    {
        if (!sockets.TryConnect(host, port, out var socket, out var connectError))
        {
            return PeerArguments.ConnectFailed(host, port, connectError);
        }

        var (messages, error) = Collect(entries);
        foreach (var message in messages)
        {
            sockets.Send(socket, host, port, message, StatsdSchema.Name, logger);
        }

        return error;
    }

    private async Task<string?> SendTcpAsync(string host, int port, IReadOnlyList<MetricsLogEntry> entries)
    {
        using var client = new TcpClient { NoDelay = true };
        if (await StatsdTcpTransport.ConnectAsync(client, host, port) is { } connectError)
        {
            return PeerArguments.ConnectFailed(host, port, connectError);
        }

        var (messages, error) = Collect(entries);
        await StatsdTcpTransport.WriteAsync(client, messages, host, port, logger);
        return error;
    }

    private (IReadOnlyList<string> Messages, string? Error) Collect(IReadOnlyList<MetricsLogEntry> entries)
    {
        var statsd = new StatsdLogger(prefix, config.UdpPacketSize, config.UseTcp, length => MetricsLog.PacketSizeTooSmall(logger, length));
        foreach (var entry in entries)
        {
            if (_writer.Write(entry, statsd) is { } error)
            {
                return (statsd.Sent, error);
            }
        }

        statsd.Close();
        return (statsd.Sent, null);
    }
}

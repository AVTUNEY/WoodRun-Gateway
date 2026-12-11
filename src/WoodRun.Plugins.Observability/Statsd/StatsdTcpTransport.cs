using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Observability.Statsd;

internal static class StatsdTcpTransport
{
    private const char Separator = '\n';
    private const string TimedOut = "timeout";

    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(1000);

    public static async Task<string?> ConnectAsync(TcpClient client, string host, int port)
    {
        using var timeout = new CancellationTokenSource(_timeout);
        try
        {
            await client.ConnectAsync(host, port, timeout.Token);
            return null;
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException)
        {
            return exception is OperationCanceledException ? TimedOut : exception.Message;
        }
    }

    public static async Task WriteAsync(TcpClient client, IReadOnlyList<string> messages, string host, int port, ILogger logger)
    {
        if (messages.Count == 0)
        {
            return;
        }

        var payload = new StringBuilder();
        foreach (var message in messages)
        {
            payload.Append(message).Append(Separator);
        }

        using var timeout = new CancellationTokenSource(_timeout);
        try
        {
            await client.GetStream().WriteAsync(Encoding.UTF8.GetBytes(payload.ToString()), timeout.Token);
        }
        catch (Exception exception) when (exception is IOException or SocketException or OperationCanceledException)
        {
            MetricsLog.SendFailed(logger, StatsdSchema.Name, host, port, exception.Message);
        }
    }
}

using System.Net;
using System.Net.Sockets;

namespace WoodRun.Balancer.Dns;

internal sealed class DnsTransport(DnsClientSettings settings)
{
    private const int MaximumUdpLength = 4096;
    private const int MaximumTcpLength = 65535;

    public async Task<DnsResponse?> QueryAsync(string name, DnsRecordType type, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < settings.Attempts; attempt++)
        {
            foreach (var nameserver in settings.Nameservers)
            {
                var id = (ushort)Random.Shared.Next(ushort.MaxValue);
                var query = DnsMessage.Query(id, name, type);
                var response = await TryUdpAsync(nameserver, query, id, cancellationToken);
                if (response is { Truncated: true })
                {
                    response = await TryTcpAsync(nameserver, query, id, cancellationToken);
                }

                if (response is not null)
                {
                    return response;
                }
            }
        }

        return null;
    }

    private async Task<DnsResponse?> TryUdpAsync(IPEndPoint nameserver, byte[] query, ushort id, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(settings.Timeout);
        using var socket = new Socket(nameserver.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        try
        {
            await socket.SendToAsync(query, nameserver, deadline.Token);
            var buffer = new byte[MaximumUdpLength];
            while (true)
            {
                var received = await socket.ReceiveFromAsync(buffer, nameserver, deadline.Token);
                var response = DnsMessage.Parse(buffer.AsSpan(0, received.ReceivedBytes));
                if (response?.Id == id)
                {
                    return response;
                }
            }
        }
        catch (Exception exception) when (exception is SocketException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<DnsResponse?> TryTcpAsync(IPEndPoint nameserver, byte[] query, ushort id, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(settings.Timeout);
        using var client = new TcpClient(nameserver.AddressFamily);
        try
        {
            await client.ConnectAsync(nameserver, deadline.Token);
            var stream = client.GetStream();
            await stream.WriteAsync(new[] { (byte)(query.Length >> 8), (byte)query.Length }, deadline.Token);
            await stream.WriteAsync(query, deadline.Token);
            var lengthBytes = new byte[2];
            await stream.ReadExactlyAsync(lengthBytes, deadline.Token);
            var buffer = new byte[Math.Min((lengthBytes[0] << 8) | lengthBytes[1], MaximumTcpLength)];
            await stream.ReadExactlyAsync(buffer, deadline.Token);
            var response = DnsMessage.Parse(buffer);
            return response?.Id == id ? response : null;
        }
        catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }
}

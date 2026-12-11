using System.Buffers;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;

namespace WoodRun.Proxy.Tests.Streams;

internal static class ClientHellos
{
    private const int RecordHeaderLength = 5;

    public static async Task<byte[]> CaptureAsync(string targetHost)
    {
        var token = TestContext.Current.CancellationToken;
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port, token);
        using var server = await listener.AcceptTcpClientAsync(token);
        var tls = new SslStream(client.GetStream(), leaveInnerStreamOpen: true, static (_, certificate, _, _) => certificate is not null);
        var handshake = tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = targetHost }, token);
        var hello = await ReadRecordAsync(server.GetStream(), token);
        server.Close();
        await Assert.ThrowsAnyAsync<Exception>(() => handshake);
        await tls.DisposeAsync();
        return hello;
    }

    public static ReadOnlySequence<byte> Split(byte[] data, int at)
    {
        var first = new Segment(data.AsMemory(0, at));
        var last = first.Append(data.AsMemory(at));
        return new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
    }

    private static async Task<byte[]> ReadRecordAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var header = new byte[RecordHeaderLength];
        await stream.ReadExactlyAsync(header, cancellationToken);
        var body = new byte[(header[3] << 8) | header[4]];
        await stream.ReadExactlyAsync(body, cancellationToken);
        return [.. header, .. body];
    }

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> memory) => Memory = memory;

        public Segment Append(ReadOnlyMemory<byte> memory)
        {
            var next = new Segment(memory) { RunningIndex = RunningIndex + Memory.Length };
            Next = next;
            return next;
        }
    }
}

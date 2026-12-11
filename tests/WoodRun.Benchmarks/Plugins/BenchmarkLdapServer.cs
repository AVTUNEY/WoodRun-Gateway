using System.Net;
using System.Net.Sockets;

namespace WoodRun.Benchmarks.Plugins;

internal sealed class BenchmarkLdapServer : IAsyncDisposable
{
    private const byte SequenceTag = 0x30;
    private const int ShortLengthLimit = 0x80;
    private const int IntegerHeaderLength = 2;
    private const int BitsPerByte = 8;

    private static readonly byte[] _bindSuccess = [0x61, 0x07, 0x0a, 0x01, 0x00, 0x04, 0x00, 0x04, 0x00];

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _accepting;

    private BenchmarkLdapServer()
    {
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public static BenchmarkLdapServer Start() => new();

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _listener.Stop();
        await _accepting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stop.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(_stop.Token);
            _ = AnswerBindsAsync(client);
        }
    }

    private async Task AnswerBindsAsync(TcpClient client)
    {
        using (client)
        {
            var stream = client.GetStream();
            try
            {
                while (true)
                {
                    var message = await ReadMessageAsync(stream);
                    var messageId = message.AsSpan(0, IntegerHeaderLength + message[1]).ToArray();
                    byte[] content = [.. messageId, .. _bindSuccess];
                    await stream.WriteAsync((byte[])[SequenceTag, (byte)content.Length, .. content], _stop.Token);
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or SocketException)
            {
                return;
            }
        }
    }

    private async Task<byte[]> ReadMessageAsync(NetworkStream stream)
    {
        var prefix = new byte[2];
        await stream.ReadExactlyAsync(prefix, _stop.Token);
        var length = (int)prefix[1];
        if (length >= ShortLengthLimit)
        {
            var lengthBytes = new byte[length - ShortLengthLimit];
            await stream.ReadExactlyAsync(lengthBytes, _stop.Token);
            length = 0;
            foreach (var octet in lengthBytes)
            {
                length = (length << BitsPerByte) | octet;
            }
        }

        var message = new byte[length];
        await stream.ReadExactlyAsync(message, _stop.Token);
        return message;
    }
}

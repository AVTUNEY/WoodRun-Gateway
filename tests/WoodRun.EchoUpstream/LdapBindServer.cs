using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.EchoUpstream;

public sealed class LdapBindServer : IAsyncDisposable
{
    public const string BaseDn = "dc=example,dc=test";
    public const string PasswordSuffix = "-secret";

    private const byte Sequence = 0x30;
    private const byte BindRequest = 0x60;
    private const byte BindResponse = 0x61;
    private const byte Success = 0;
    private const byte InvalidCredentials = 49;

    private readonly TcpListener _listener = new(IPAddress.Any, 0);
    private readonly CancellationTokenSource _stopping = new();
    private Task? _acceptLoop;

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Start()
    {
        _listener.Start();
        _acceptLoop = AcceptLoopAsync(_stopping.Token);
    }

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Stop();
        if (_acceptLoop is not null)
        {
            await _acceptLoop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        _stopping.Dispose();
    }

    private async Task AcceptLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var client = await _listener.AcceptTcpClientAsync(cancellationToken);
            _ = ServeAsync(client, cancellationToken);
        }
    }

    private static async Task ServeAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            var stream = client.GetStream();
            try
            {
                while (await ReadMessageAsync(stream, cancellationToken) is { } message)
                {
                    if (Answer(message) is { } reply)
                    {
                        await stream.WriteAsync(reply, cancellationToken);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or EndOfStreamException)
            {
                return;
            }
        }
    }

    private static async Task<byte[]?> ReadMessageAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var header = new byte[2];
        if (await stream.ReadAtLeastAsync(header, 2, throwOnEndOfStream: false, cancellationToken) < 2)
        {
            return null;
        }

        var length = (int)header[1];
        if ((length & 0x80) != 0)
        {
            var size = new byte[length & 0x7f];
            await stream.ReadExactlyAsync(size, cancellationToken);
            length = size.Aggregate(0, static (total, part) => (total << 8) | part);
        }

        var body = new byte[length];
        await stream.ReadExactlyAsync(body, cancellationToken);
        return body;
    }

    private static byte[]? Answer(byte[] message)
    {
        var reader = new BerCursor(message);
        var messageId = reader.ReadInteger();
        if (reader.PeekTag() != BindRequest)
        {
            return null;
        }

        var bind = new BerCursor(reader.ReadValue());
        bind.ReadInteger();
        var name = Encoding.UTF8.GetString(bind.ReadValue());
        var password = Encoding.UTF8.GetString(bind.ReadValue());
        return Response(messageId, Accepts(name, password) ? Success : InvalidCredentials);
    }

    private static bool Accepts(string name, string password)
    {
        var suffix = "," + BaseDn;
        var separator = name.IndexOf('=', StringComparison.Ordinal);
        if (!name.EndsWith(suffix, StringComparison.Ordinal) || separator < 0)
        {
            return false;
        }

        var user = name[(separator + 1)..^suffix.Length];
        return password == user + PasswordSuffix;
    }

    private static byte[] Response(int messageId, byte code)
    {
        byte[] result = [0x0a, 0x01, code, 0x04, 0x00, 0x04, 0x00];
        byte[] operation = [BindResponse, (byte)result.Length, .. result];
        byte[] id = [0x02, 0x01, (byte)messageId];
        return [Sequence, (byte)(id.Length + operation.Length), .. id, .. operation];
    }
}

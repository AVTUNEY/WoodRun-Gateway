using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;

namespace WoodRun.Pdk.Redis;

public sealed class RedisConnection : IAsyncDisposable
{
    private readonly TcpClient _client;
    private readonly Stream _stream;
    private readonly BufferedStream _reader;

    private RedisConnection(TcpClient client, Stream stream)
    {
        _client = client;
        _stream = stream;
        _reader = new BufferedStream(stream);
    }

    public static async Task<RedisConnection> OpenAsync(RedisSettings settings, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var client = new TcpClient { NoDelay = true, ReceiveTimeout = settings.Timeout, SendTimeout = settings.Timeout };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(settings.Timeout);
        await client.ConnectAsync(settings.Host ?? "localhost", settings.Port, timeout.Token);
        Stream stream = client.GetStream();
        if (settings.Ssl)
        {
            var ssl = new SslStream(stream, leaveInnerStreamOpen: false, (_, _, _, errors) => !settings.SslVerify || errors == SslPolicyErrors.None);
            await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = settings.ServerName ?? settings.Host }, timeout.Token);
            stream = ssl;
        }

        var connection = new RedisConnection(client, stream);
        await connection.InitializeAsync(settings, timeout.Token);
        return connection;
    }

    public async Task<RedisReply> SendAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var command = new StringBuilder().Append('*').Append(arguments.Count).Append("\r\n");
        foreach (var argument in arguments)
        {
            command.Append('$').Append(Encoding.UTF8.GetByteCount(argument)).Append("\r\n").Append(argument).Append("\r\n");
        }

        await _stream.WriteAsync(Encoding.UTF8.GetBytes(command.ToString()), cancellationToken);
        await _stream.FlushAsync(cancellationToken);
        return await ReadAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _reader.DisposeAsync();
        _client.Dispose();
    }

    private async Task InitializeAsync(RedisSettings settings, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(settings.Password))
        {
            var reply = await SendAsync(string.IsNullOrEmpty(settings.Username) ? ["AUTH", settings.Password] : ["AUTH", settings.Username, settings.Password], cancellationToken);
            ThrowOnError(reply);
        }

        if (settings.Database != 0)
        {
            ThrowOnError(await SendAsync(["SELECT", settings.Database.ToString(CultureInfo.InvariantCulture)], cancellationToken));
        }
    }

    private async Task<RedisReply> ReadAsync(CancellationToken cancellationToken)
    {
        var line = await ReadLineAsync(cancellationToken);
        var payload = line[1..];
        return line[0] switch
        {
            '+' => new RedisReply(payload, null, null, null),
            '-' => new RedisReply(null, null, null, payload),
            ':' => new RedisReply(null, long.Parse(payload, CultureInfo.InvariantCulture), null, null),
            '$' => await BulkAsync(int.Parse(payload, CultureInfo.InvariantCulture), cancellationToken),
            '*' => await ArrayAsync(int.Parse(payload, CultureInfo.InvariantCulture), cancellationToken),
            _ => throw new IOException("unexpected redis reply: " + line),
        };
    }

    private async Task<RedisReply> BulkAsync(int length, CancellationToken cancellationToken)
    {
        if (length < 0)
        {
            return RedisReply.Null;
        }

        var buffer = new byte[length + 2];
        await _reader.ReadExactlyAsync(buffer, cancellationToken);
        return new RedisReply(Encoding.UTF8.GetString(buffer, 0, length), null, null, null);
    }

    private async Task<RedisReply> ArrayAsync(int count, CancellationToken cancellationToken)
    {
        if (count < 0)
        {
            return RedisReply.Null;
        }

        var items = new List<RedisReply>(count);
        for (var index = 0; index < count; index++)
        {
            items.Add(await ReadAsync(cancellationToken));
        }

        return new RedisReply(null, null, items, null);
    }

    private async Task<string> ReadLineAsync(CancellationToken cancellationToken)
    {
        var line = new StringBuilder();
        var single = new byte[1];
        while (true)
        {
            await _reader.ReadExactlyAsync(single, cancellationToken);
            if (single[0] == '\n' && line.Length > 0 && line[^1] == '\r')
            {
                return line.ToString(0, line.Length - 1);
            }

            line.Append((char)single[0]);
        }
    }

    private static void ThrowOnError(RedisReply reply)
    {
        if (reply.IsError)
        {
            throw new IOException(reply.Error);
        }
    }
}

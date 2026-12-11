using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

internal sealed class ResponseRatelimitingRedisStub : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stopping = new();
    private readonly ConcurrentDictionary<int, ConcurrentDictionary<string, long>> _databases = new();
    private readonly ConcurrentDictionary<string, (string Password, IReadOnlySet<string>? Commands)> _users = new(StringComparer.Ordinal);
    private readonly Task _accepting;
    private readonly X509Certificate2? _certificate;

    public ResponseRatelimitingRedisStub(bool tls = false)
    {
        _certificate = tls ? SelfSigned() : null;
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public ConcurrentDictionary<string, long> ExpirationSeconds { get; } = new(StringComparer.Ordinal);

    public void AddUser(string name, string password, IReadOnlySet<string>? commands = null) => _users[name] = (password, commands);

    public int KeyCount(int database) => _databases.TryGetValue(database, out var keys) ? keys.Count : 0;

    public long? Value(int database, string key) => _databases.TryGetValue(database, out var keys) && keys.TryGetValue(key, out var value) ? value : null;

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _listener.Stop();
        await _accepting.ContinueWith(static _ => { }, TaskScheduler.Default);
        _stopping.Dispose();
        _certificate?.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync(_stopping.Token);
            }
            catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            _ = ServeAsync(client);
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            var session = new Session();
            try
            {
                await using var stream = await OpenAsync(client);
                while (await ResponseRatelimitingResp.ReadCommandAsync(stream, _stopping.Token) is { } command)
                {
                    await stream.WriteAsync(Encoding.UTF8.GetBytes(Execute(session, command)), _stopping.Token);
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or ObjectDisposedException or System.Security.Authentication.AuthenticationException)
            {
                return;
            }
        }
    }

    private async Task<Stream> OpenAsync(TcpClient client)
    {
        if (_certificate is null)
        {
            return client.GetStream();
        }

        var tls = new SslStream(client.GetStream(), leaveInnerStreamOpen: false);
        await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = _certificate }, _stopping.Token);
        return tls;
    }

    private static X509Certificate2 SelfSigned()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=redis.test", key, HashAlgorithmName.SHA256);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pkcs12), null);
    }

    private string Execute(Session session, IReadOnlyList<string> command)
    {
        var name = command[0].ToLowerInvariant();
        if (name == "auth")
        {
            return Authenticate(session, command);
        }

        if (session.Commands is { } allowed && !allowed.Contains(name))
        {
            return $"-NOPERM User {session.User} has no permissions to run the '{name}' command\r\n";
        }

        var keys = _databases.GetOrAdd(session.Database, static _ => new(StringComparer.Ordinal));
        return name switch
        {
            "ping" => "+PONG\r\n",
            "select" => Select(session, command[1]),
            "get" => keys.TryGetValue(command[1], out var value) ? Bulk(value.ToString(CultureInfo.InvariantCulture)) : "$-1\r\n",
            "exists" => Integer(keys.ContainsKey(command[1]) ? 1 : 0),
            "incrby" => Integer(keys.AddOrUpdate(command[1], long.Parse(command[2], CultureInfo.InvariantCulture), (_, existing) => existing + long.Parse(command[2], CultureInfo.InvariantCulture))),
            "expire" => Expire(keys, command[1], command[2]),
            _ => $"-ERR unknown command '{name}'\r\n",
        };
    }

    private string Authenticate(Session session, IReadOnlyList<string> command)
    {
        if (command.Count != 3 || !_users.TryGetValue(command[1], out var user) || user.Password != command[2])
        {
            return "-WRONGPASS invalid username-password pair or user is disabled.\r\n";
        }

        session.User = command[1];
        session.Commands = user.Commands;
        return "+OK\r\n";
    }

    private string Expire(ConcurrentDictionary<string, long> keys, string key, string seconds)
    {
        if (!keys.ContainsKey(key))
        {
            return Integer(0);
        }

        ExpirationSeconds[key] = long.Parse(seconds, CultureInfo.InvariantCulture);
        return Integer(1);
    }

    private static string Select(Session session, string database)
    {
        session.Database = int.Parse(database, CultureInfo.InvariantCulture);
        return "+OK\r\n";
    }

    private static string Bulk(string value) => $"${Encoding.UTF8.GetByteCount(value)}\r\n{value}\r\n";

    private static string Integer(long value) => string.Create(CultureInfo.InvariantCulture, $":{value}\r\n");

    private sealed class Session
    {
        public int Database { get; set; }

        public string User { get; set; } = "default";

        public IReadOnlySet<string>? Commands { get; set; }
    }
}

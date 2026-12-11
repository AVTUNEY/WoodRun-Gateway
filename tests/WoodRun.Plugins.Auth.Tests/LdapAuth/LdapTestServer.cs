using System.Collections.Concurrent;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using WoodRun.Plugins.Auth.LdapAuth;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed class LdapTestServer : IAsyncDisposable
{
    public const string BindDn = "cn=einstein,ou=scientists,dc=ldap,dc=mashape,dc=com";
    public const string Password = "pass:w2rd1111A$";
    public const string BaseDn = "ou=scientists,dc=ldap,dc=mashape,dc=com";

    private const int Success = 0;
    private const int InvalidCredentials = 49;
    private const int ProtocolError = 2;

    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly X509Certificate2 _certificate;
    private readonly bool _ldaps;
    private readonly Task _accepting;
    private int _connections;
    private int _binds;
    private int _startTls;

    public LdapTestServer(bool ldaps = false)
    {
        _certificate = LdapTestCertificates.Server;
        _ldaps = ldaps;
        _listener.Start();
        _accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public int Connections => Volatile.Read(ref _connections);

    public int Binds => Volatile.Read(ref _binds);

    public int StartTlsRequests => Volatile.Read(ref _startTls);

    public ConcurrentQueue<long> MessageIds { get; } = new();

    public ConcurrentQueue<string> BoundNames { get; } = new();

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
            Interlocked.Increment(ref _connections);
            _ = ServeAsync(client);
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            Stream stream = client.GetStream();
            try
            {
                stream = _ldaps ? await SecureAsync(stream) : stream;
                while (await ReadAsync(stream) is { } message)
                {
                    stream = await AnswerAsync(stream, message);
                }
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or SocketException or ObjectDisposedException or System.Security.Authentication.AuthenticationException)
            {
                return;
            }
            finally
            {
                await stream.DisposeAsync();
            }
        }
    }

    private async Task<byte[]?> ReadAsync(Stream stream)
    {
        try
        {
            return await LdapMessageReader.ReadAsync(stream, _stop.Token);
        }
        catch (EndOfStreamException)
        {
            return null;
        }
    }

    private async Task<Stream> AnswerAsync(Stream stream, byte[] message)
    {
        Assert.Null(Asn1Reader.Decode(message, 0, out var offset, out var id));
        Assert.Null(Asn1Reader.ReadHeader(message, offset, out var operation));
        MessageIds.Enqueue(id.Number!.Value);
        switch (operation.Tag)
        {
            case LdapOperations.BindRequest:
                await stream.WriteAsync(Response(id.Number.Value, LdapOperations.BindResponse, Bind(message, operation)), _stop.Token);
                return stream;
            case LdapOperations.ExtendedRequest:
                Interlocked.Increment(ref _startTls);
                await stream.WriteAsync(Response(id.Number.Value, LdapOperations.ExtendedResponse, Success), _stop.Token);
                return await SecureAsync(stream);
            default:
                await stream.WriteAsync(Response(id.Number.Value, operation.Tag + 1, ProtocolError), _stop.Token);
                return stream;
        }
    }

    private int Bind(byte[] message, Asn1Header operation)
    {
        Interlocked.Increment(ref _binds);
        Assert.Null(Asn1Reader.Decode(message, operation.ContentOffset, out var offset, out var version));
        Assert.Equal(3, version.Number);
        Assert.Null(Asn1Reader.ReadHeader(message, offset, out var name));
        var who = Encoding.UTF8.GetString(message, name.ContentOffset, name.Length);
        Assert.Null(Asn1Reader.ReadHeader(message, name.ContentOffset + name.Length, out var authentication));
        Assert.Equal(Asn1Classes.ContextSpecific, authentication.Class);
        var password = Encoding.UTF8.GetString(message, authentication.ContentOffset, authentication.Length);
        BoundNames.Enqueue(who);
        return who == BindDn && password == Password ? Success : InvalidCredentials;
    }

    private async Task<Stream> SecureAsync(Stream stream)
    {
        var tls = new SslStream(stream, leaveInnerStreamOpen: false);
        await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = _certificate }, _stop.Token);
        return tls;
    }

    private static byte[] Response(long messageId, int operation, int resultCode)
    {
        byte[] result = [.. Asn1Writer.EncodeEnumerated(resultCode), .. Asn1Writer.EncodeOctetString([]), .. Asn1Writer.EncodeOctetString([])];
        byte[] message = [.. Asn1Writer.EncodeInteger(messageId), .. Asn1Writer.PutObject(operation, Asn1Classes.Application, constructed: true, result)];
        return Asn1Writer.EncodeSequence(message);
    }
}

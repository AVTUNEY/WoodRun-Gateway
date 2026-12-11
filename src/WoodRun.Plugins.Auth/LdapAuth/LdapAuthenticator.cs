using System.Globalization;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using Microsoft.Extensions.Logging;

namespace WoodRun.Plugins.Auth.LdapAuth;

internal sealed class LdapAuthenticator
{
    private const string StartTlsPoolSuffix = ":starttls";
    private const double DefaultTimeoutMilliseconds = 60000;
    private const string TimeoutError = "timeout";

    private static readonly RemoteCertificateValidationCallback _verifyCertificate = static (_, _, _, errors) => errors == SslPolicyErrors.None;
    private static readonly RemoteCertificateValidationCallback _acceptCertificate = static (_, certificate, _, _) => certificate is not null;

    private readonly LdapAuthConfig _config;
    private readonly LdapConnectionPool _pool;
    private readonly LdapClient _client;
    private readonly WoodRun.Pdk.Plugins.PluginServices _services;
    private readonly TimeProvider _time;
    private readonly ILogger _logger;
    private readonly string _endpoint;
    private readonly string _poolKey;
    private readonly TimeSpan _timeout;
    private readonly byte[] _dnPrefix;
    private readonly byte[] _dnSuffix;

    public LdapAuthenticator(LdapAuthConfig config, LdapConnectionPool pool, LdapClient client, WoodRun.Pdk.Plugins.PluginServices services, ILogger logger)
    {
        _config = config;
        _pool = pool;
        _client = client;
        _services = services;
        _time = services.TimeProvider;
        _logger = logger;
        _endpoint = string.Concat(config.LdapHost, ":", config.LdapPort.ToString(CultureInfo.InvariantCulture));
        _poolKey = config.StartTls ? string.Concat(_endpoint, StartTlsPoolSuffix) : _endpoint;
        _timeout = TimeSpan.FromMilliseconds(TimeoutMilliseconds(config.Timeout));
        _dnPrefix = Encoding.UTF8.GetBytes(string.Concat(config.Attribute, "="));
        _dnSuffix = Encoding.UTF8.GetBytes(string.Concat(",", config.BaseDn));
    }

    public async Task<LdapBindOutcome> AuthenticateAsync(byte[] username, byte[] password)
    {
        var connection = _pool.Take(_poolKey);
        if (connection is null)
        {
            using var peer = _services.ObserveSocketPeer(_config.LdapHost, _config.LdapPort, datagram: false);
            connection = await ConnectAsync();
            if (connection is null)
            {
                return LdapBindOutcome.Unreachable;
            }

            if (await SecureAsync(connection) is { } failure)
            {
                connection.Dispose();
                return failure;
            }
        }

        var result = await ExchangeAsync(connection, Who(username), password);
        _pool.Return(_poolKey, connection, _config.Keepalive);
        if (result.Error is { } error)
        {
            LdapAuthLog.AuthenticationFailed(_logger, error);
        }

        return result.Succeeded ? LdapBindOutcome.Authenticated : LdapBindOutcome.Rejected;
    }

    private async Task<LdapConnection?> ConnectAsync()
    {
        var client = new TcpClient { NoDelay = true };
        using var timeout = new CancellationTokenSource(_timeout, _time);
        try
        {
            await client.ConnectAsync(_config.LdapHost, _config.LdapPort, timeout.Token);
            return new LdapConnection(client);
        }
        catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException)
        {
            client.Dispose();
            var error = exception is OperationCanceledException ? TimeoutError : exception.Message;
            LdapAuthLog.ConnectFailed(_logger, _config.LdapHost, _config.LdapPort, error);
            LdapAuthLog.AuthenticationFailed(_logger, error);
            return null;
        }
    }

    private async Task<LdapBindOutcome?> SecureAsync(LdapConnection connection)
    {
        if (_config.StartTls)
        {
            var started = await StartTlsAsync(connection);
            if (started.Error is { } error)
            {
                LdapAuthLog.AuthenticationFailed(_logger, error);
                return LdapBindOutcome.Unreachable;
            }
        }

        if ((_config.StartTls || _config.Ldaps) && !await HandshakeAsync(connection))
        {
            return LdapBindOutcome.Rejected;
        }

        return null;
    }

    private async Task<LdapOperationResult> StartTlsAsync(LdapConnection connection)
    {
        using var timeout = new CancellationTokenSource(_timeout, _time);
        try
        {
            return await _client.StartTlsAsync(connection.Stream, timeout.Token);
        }
        catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            connection.Dispose();
            throw new IOException(exception is OperationCanceledException ? TimeoutError : exception.Message, exception);
        }
    }

    private async Task<bool> HandshakeAsync(LdapConnection connection)
    {
        var tls = new SslStream(connection.Stream, leaveInnerStreamOpen: false, _config.VerifyLdapHost ? _verifyCertificate : _acceptCertificate);
        using var timeout = new CancellationTokenSource(_timeout, _time);
        try
        {
            await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = _config.LdapHost }, timeout.Token);
            connection.Stream = tls;
            return true;
        }
        catch (Exception exception) when (exception is AuthenticationException or IOException or SocketException or OperationCanceledException)
        {
            await tls.DisposeAsync();
            var error = exception is OperationCanceledException ? TimeoutError : exception.Message;
            LdapAuthLog.AuthenticationFailed(_logger, string.Concat("failed to do SSL handshake with ", _endpoint, ": ", error));
            return false;
        }
    }

    private async Task<LdapOperationResult> ExchangeAsync(LdapConnection connection, byte[] who, byte[] password)
    {
        using var timeout = new CancellationTokenSource(_timeout, _time);
        try
        {
            return await _client.BindAsync(connection.Stream, who, password, timeout.Token);
        }
        catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException or ObjectDisposedException)
        {
            connection.Dispose();
            throw new IOException(exception is OperationCanceledException ? TimeoutError : exception.Message, exception);
        }
    }

    private byte[] Who(byte[] username) => [.. _dnPrefix, .. username, .. _dnSuffix];

    private static double TimeoutMilliseconds(double? configured) =>
        configured is { } value && (long)value > 0 ? (long)value : DefaultTimeoutMilliseconds;
}

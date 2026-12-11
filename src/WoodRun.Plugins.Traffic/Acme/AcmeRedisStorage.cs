using System.Globalization;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.Acme;

internal sealed class AcmeRedisStorage(AcmeRedisOptions options, ILogger logger) : IAcmeStorage
{
    private const int TimeoutMilliseconds = 1000;
    private const string Exists = "exists";
    private const string FirstCursor = "0";

    public async Task<string?> AddAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        var name = options.Namespace + key;
        var (reply, error) = await OperateAsync(["SETNX", name, value], cancellationToken);
        if (error is not null)
        {
            return error;
        }

        return reply?.Number == 0 ? Exists : await ExpireAsync(name, ttl, cancellationToken);
    }

    public async Task<string?> SetAsync(string key, string value, double? ttl, CancellationToken cancellationToken)
    {
        var name = options.Namespace + key;
        var (_, error) = await OperateAsync(["SET", name, value], cancellationToken);
        return error ?? await ExpireAsync(name, ttl, cancellationToken);
    }

    public async Task<string?> DeleteAsync(string key, CancellationToken cancellationToken) =>
        (await OperateAsync(["DEL", options.Namespace + key], cancellationToken)).Error;

    public async Task<AcmeStorageRead> GetAsync(string key, CancellationToken cancellationToken)
    {
        var (reply, error) = await OperateAsync(["GET", options.Namespace + key], cancellationToken);
        return error is null ? AcmeStorageRead.Found(reply?.Text) : AcmeStorageRead.Failed(error);
    }

    public async Task<AcmeStorageList> ListAsync(string? prefix, CancellationToken cancellationToken)
    {
        var pattern = options.Namespace + (prefix ?? "") + "*";
        var cursor = FirstCursor;
        var keys = new List<string>();
        do
        {
            var (reply, error) = await OperateAsync(["SCAN", cursor, "MATCH", pattern, "COUNT", options.ScanCount.ToString(CultureInfo.InvariantCulture)], cancellationToken);
            if (reply?.Items is not [{ Text: { } next }, { Items: { } found }])
            {
                return AcmeStorageList.Failed(error);
            }

            cursor = next;
            keys.AddRange(found.Select(static item => item.Text).OfType<string>());
        }
        while (cursor != FirstCursor);

        return AcmeStorageList.Of(RemoveNamespace(keys));
    }

    private List<string> RemoveNamespace(List<string> keys)
    {
        if (options.Namespace.Length == 0)
        {
            return keys;
        }

        for (var index = 0; index < keys.Count; index++)
        {
            if (keys[index].StartsWith(options.Namespace, StringComparison.Ordinal))
            {
                keys[index] = keys[index][options.Namespace.Length..];
            }
            else
            {
                AcmeLog.UnexpectedNamespace(logger, keys[index], options.Namespace);
            }
        }

        return keys;
    }

    private async Task<string?> ExpireAsync(string name, double? ttl, CancellationToken cancellationToken)
    {
        if (ttl is not { } seconds)
        {
            return null;
        }

        var milliseconds = ((long)Math.Floor(seconds * 1000)).ToString(CultureInfo.InvariantCulture);
        return (await OperateAsync(["PEXPIRE", name, milliseconds], cancellationToken)).Error;
    }

    private async Task<(RedisReply? Reply, string? Error)> OperateAsync(IReadOnlyList<string> command, CancellationToken cancellationToken)
    {
        RedisConnection connection;
        try
        {
            connection = await RedisConnection.OpenAsync(Settings(), cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or System.Net.Sockets.SocketException or OperationCanceledException or System.Security.Authentication.AuthenticationException)
        {
            return (null, exception.Message);
        }

        await using (connection)
        {
            return await SendAsync(connection, command, cancellationToken);
        }
    }

    private async Task<(RedisReply? Reply, string? Error)> SendAsync(RedisConnection connection, IReadOnlyList<string> command, CancellationToken cancellationToken)
    {
        try
        {
            if (Authentication() is { } auth && await connection.SendAsync(auth, cancellationToken) is { IsError: true } refused)
            {
                return (null, "authentication failed " + refused.Error);
            }

            if (options.Database is { } database && await connection.SendAsync(["SELECT", database.ToString(CultureInfo.InvariantCulture)], cancellationToken) is { IsError: true } rejected)
            {
                return (null, "can't select database " + rejected.Error);
            }

            var reply = await connection.SendAsync(command, cancellationToken);
            return reply.IsError ? (null, reply.Error) : (reply, null);
        }
        catch (IOException exception)
        {
            return (null, exception.Message);
        }
    }

    private string[]? Authentication() => (options.Username, options.Password, options.Auth) switch
    {
        ({ } username, { } password, _) => ["AUTH", username, password],
        (_, { } password, _) => ["AUTH", password],
        (_, _, { } auth) => ["AUTH", auth],
        _ => null,
    };

    private RedisSettings Settings() => new()
    {
        Host = options.Host,
        Port = options.Port,
        Timeout = TimeoutMilliseconds,
        Ssl = options.Ssl,
        SslVerify = options.SslVerify,
        ServerName = options.SslServerName,
    };
}

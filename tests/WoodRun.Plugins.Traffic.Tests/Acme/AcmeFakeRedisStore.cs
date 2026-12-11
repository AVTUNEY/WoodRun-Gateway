using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.Tests.Acme;

internal sealed class AcmeFakeRedisStore(string? password)
{
    public const string DefaultUser = "default";

    private const string NoAuth = "-NOAUTH Authentication required.";
    private const string WrongPass = "-WRONGPASS invalid username-password pair or user is disabled.";
    private const string Ok = "+OK";

    private readonly ConcurrentDictionary<(string Database, string Key), (string Value, DateTimeOffset? ExpiresAt)> _data = new();

    public string Execute(AcmeFakeRedisSession session, IReadOnlyList<string> command)
    {
        var name = command[0].ToUpperInvariant();
        if (name == "AUTH")
        {
            return Authenticate(session, command);
        }

        if (password is not null && !session.Authenticated)
        {
            return NoAuth;
        }

        return name switch
        {
            "SELECT" => Select(session, command[1]),
            "GET" => Get(session, command[1]) is { } value ? Bulk(value) : "$-1",
            "SET" => Set(session, command[1], command[2]),
            "SETNX" => Get(session, command[1]) is null ? Integer(Set(session, command[1], command[2]) == Ok ? 1 : 0) : Integer(0),
            "PEXPIRE" => Expire(session, command[1], long.Parse(command[2], CultureInfo.InvariantCulture)),
            "DEL" => Integer(_data.TryRemove((session.Database, command[1]), out _) ? 1 : 0),
            "SCAN" => Scan(session, command),
            _ => "-ERR unknown command '" + command[0] + "'",
        };
    }

    private string Authenticate(AcmeFakeRedisSession session, IReadOnlyList<string> command)
    {
        var user = command.Count > 2 ? command[1] : DefaultUser;
        var secret = command[^1];
        session.Authenticated = password is not null && user == DefaultUser && secret == password;
        return session.Authenticated ? Ok : WrongPass;
    }

    private static string Select(AcmeFakeRedisSession session, string database)
    {
        session.Database = database;
        return Ok;
    }

    private string? Get(AcmeFakeRedisSession session, string key)
    {
        if (!_data.TryGetValue((session.Database, key), out var entry))
        {
            return null;
        }

        if (entry.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            _data.TryRemove((session.Database, key), out _);
            return null;
        }

        return entry.Value;
    }

    private string Set(AcmeFakeRedisSession session, string key, string value)
    {
        _data[(session.Database, key)] = (value, null);
        return Ok;
    }

    private string Expire(AcmeFakeRedisSession session, string key, long milliseconds)
    {
        if (Get(session, key) is not { } value)
        {
            return Integer(0);
        }

        _data[(session.Database, key)] = (value, DateTimeOffset.UtcNow.AddMilliseconds(milliseconds));
        return Integer(1);
    }

    private string Scan(AcmeFakeRedisSession session, IReadOnlyList<string> command)
    {
        var cursor = int.Parse(command[1], CultureInfo.InvariantCulture);
        var pattern = new Regex("^" + Regex.Escape(command[3]).Replace("\\*", ".*", StringComparison.Ordinal) + "$", RegexOptions.CultureInvariant);
        var count = int.Parse(command[5], CultureInfo.InvariantCulture);
        var keys = _data.Keys.Where(key => key.Database == session.Database).Select(static key => key.Key).Order(StringComparer.Ordinal).ToList();
        var page = keys.Skip(cursor).Take(count).Where(key => pattern.IsMatch(key) && Get(session, key) is not null).ToList();
        var next = cursor + count >= keys.Count ? "0" : (cursor + count).ToString(CultureInfo.InvariantCulture);
        return "*2\r\n" + Bulk(next) + "\r\n*" + page.Count + (page.Count == 0 ? "" : "\r\n" + string.Join("\r\n", page.Select(Bulk)));
    }

    private static string Bulk(string value) => "$" + System.Text.Encoding.UTF8.GetByteCount(value) + "\r\n" + value;

    private static string Integer(long value) => ":" + value.ToString(CultureInfo.InvariantCulture);
}

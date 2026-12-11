using System.Collections.Concurrent;

namespace WoodRun.Balancer.Dns;

internal sealed class DnsCache(DnsClientSettings settings, TimeProvider time)
{
    private const int Capacity = 10_000;

    private readonly ConcurrentDictionary<string, DnsResult> _entries = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, DnsRecordType> _lastSuccess = new(StringComparer.Ordinal);

    public DnsResult? Get(string key)
    {
        if (!_entries.TryGetValue(key, out var entry))
        {
            return null;
        }

        if (time.GetUtcNow() > entry.Expires.AddSeconds(settings.StaleTtl))
        {
            _entries.TryRemove(key, out _);
            return null;
        }

        return entry;
    }

    public void Set(string key, DnsResult result)
    {
        if (!result.IsFound && Get(key) is { IsFound: true } && result.ErrorCode != DnsErrors.NameError)
        {
            return;
        }

        if (_entries.Count >= Capacity)
        {
            _entries.Clear();
        }

        _entries[key] = result.Expires == DateTimeOffset.MaxValue ? result with { Expires = time.GetUtcNow().AddSeconds(Ttl(result)) } : result;
    }

    public DnsRecordType? LastSuccess(string name) => _lastSuccess.TryGetValue(name, out var type) ? type : null;

    public void SetLastSuccess(string name, DnsRecordType? type)
    {
        if (type is { } value)
        {
            _lastSuccess[name] = value;
            return;
        }

        _lastSuccess.TryRemove(name, out _);
    }

    public static string Key(string name, DnsRecordType? type) => (type is null ? "none" : ((int)type.Value).ToString(System.Globalization.CultureInfo.InvariantCulture)) + ":" + name;

    private double Ttl(DnsResult result) => result switch
    {
        { IsFound: true } => settings.ValidTtl ?? result.Records.Min(static record => record.Ttl),
        { ErrorCode: DnsErrors.NameError or DnsErrors.Empty } => settings.NotFoundTtl,
        _ => settings.ErrorTtl,
    };
}

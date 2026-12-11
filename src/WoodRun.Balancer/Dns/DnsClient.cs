using System.Net;
using System.Net.Sockets;

namespace WoodRun.Balancer.Dns;

public sealed class DnsClient
{
    private const int MaximumDepth = 10;

    private readonly DnsClientSettings _settings;
    private readonly TimeProvider _time;
    private readonly DnsCache _cache;
    private readonly DnsTransport _transport;
    private readonly DnsPicker _picker = new();

    public DnsClient(DnsClientSettings settings, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _time = time;
        _cache = new DnsCache(settings, time);
        _transport = new DnsTransport(settings);
    }

    public Task<DnsResult> ResolveAsync(string name, DnsRecordType? type, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        return ResolveAsync(name.ToLowerInvariant(), type, 0, cancellationToken);
    }

    public Task<(IPAddress? Address, int Port, string? Error)> ToIpAsync(string name, int port, CancellationToken cancellationToken) =>
        ToIpAsync(name, port, null, cancellationToken);

    public async Task<(IPAddress? Address, int Port, string? Error)> ToIpAsync(string name, int port, Action<bool>? cacheLookup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        var current = name;
        for (var depth = 0; depth < MaximumDepth; depth++)
        {
            var result = await ResolveAsync(current.ToLowerInvariant(), null, 0, cancellationToken, cacheLookup);
            if (!result.IsFound)
            {
                return (null, 0, result.Error);
            }

            if (result.Records[0].Type != DnsRecordType.Srv)
            {
                var address = _picker.RoundRobin(result.Records).Address!;
                return (IPAddress.Parse(address.Trim('[', ']')), port, null);
            }

            var service = DnsPicker.WeightedSrv(result.Records);
            current = service.Target!;
            port = service.Port == 0 ? port : service.Port;
        }

        return (null, 0, "recursion detected");
    }

    private async Task<DnsResult> ResolveAsync(string name, DnsRecordType? type, int depth, CancellationToken cancellationToken, Action<bool>? cacheLookup = null)
    {
        if (depth > MaximumDepth)
        {
            return DnsResult.Failed(DnsErrors.Empty, "recursion detected");
        }

        var shortKey = "short:" + DnsCache.Key(name, type);
        if (_cache.Get(shortKey) is { } cached && !cached.IsExpired(_time.GetUtcNow()))
        {
            cacheLookup?.Invoke(true);
            return await FollowAsync(cached, type, depth, cancellationToken);
        }

        cacheLookup?.Invoke(false);
        if (IPAddress.TryParse(name.Trim('[', ']'), out var literal))
        {
            var literalType = literal.AddressFamily == AddressFamily.InterNetworkV6 ? DnsRecordType.Aaaa : DnsRecordType.A;
            return DnsResult.Found([new DnsRecord { Name = name, Type = literalType, Ttl = int.MaxValue, Address = literal.ToString() }]);
        }

        return await SearchAsync(name, type, shortKey, depth, cancellationToken);
    }

    private async Task<DnsResult> SearchAsync(string name, DnsRecordType? type, string shortKey, int depth, CancellationToken cancellationToken)
    {
        var last = DnsResult.Failed(DnsErrors.Empty, DnsErrors.Client(DnsErrors.Empty));
        foreach (var (candidate, candidateType) in DnsSearch.Candidates(name, type, _settings, _cache))
        {
            var result = await LookupAsync(candidate, candidateType, cancellationToken);
            if (!result.IsFound)
            {
                last = result.ErrorCode is { } code && code != DnsErrors.Empty ? result with { Error = DnsErrors.Server(code) } : result;
                continue;
            }

            if (type is null)
            {
                _cache.SetLastSuccess(candidate, candidateType);
            }

            if (type != DnsRecordType.Srv && candidateType == DnsRecordType.Srv && result.Records.All(record => record.Target == candidate))
            {
                last = DnsResult.Failed(DnsErrors.Empty, "recursion detected");
                continue;
            }

            _cache.Set(shortKey, result);
            return await FollowAsync(result, type, depth, cancellationToken);
        }

        _cache.SetLastSuccess(name, null);
        return last;
    }

    private Task<DnsResult> FollowAsync(DnsResult result, DnsRecordType? type, int depth, CancellationToken cancellationToken) =>
        result.Records[0].Type == DnsRecordType.Cname && type != DnsRecordType.Cname
            ? ResolveAsync(result.Records[0].Target!, null, depth + 1, cancellationToken)
            : Task.FromResult(result);

    private async Task<DnsResult> LookupAsync(string name, DnsRecordType type, CancellationToken cancellationToken)
    {
        if (_settings.Hosts.TryGetValue(HostsFile.Key(name, type), out var hosts))
        {
            return DnsResult.Found(hosts);
        }

        var key = DnsCache.Key(name, type);
        if (_cache.Get(key) is { } cached)
        {
            if (cached.IsExpired(_time.GetUtcNow()))
            {
                _ = QueryAsync(name, type, key, CancellationToken.None);
            }

            return cached;
        }

        return await QueryAsync(name, type, key, cancellationToken);
    }

    private async Task<DnsResult> QueryAsync(string name, DnsRecordType type, string key, CancellationToken cancellationToken)
    {
        var response = await _transport.QueryAsync(name, type, cancellationToken);
        var result = response switch
        {
            null => DnsResult.Failed(2, DnsErrors.Server(2)),
            { ResponseCode: not 0 } => DnsResult.Failed(response.ResponseCode, DnsErrors.Server(response.ResponseCode)),
            _ => Answer(name, type, response.Answers),
        };
        _cache.Set(key, result);
        return result;
    }

    private DnsResult Answer(string name, DnsRecordType type, IReadOnlyList<DnsRecord> answers)
    {
        var matching = answers.Where(record => record.Type == type && record.Name == name.TrimEnd('.')).ToList();
        foreach (var other in answers.Where(record => !matching.Contains(record)).GroupBy(static record => (record.Type, record.Name)))
        {
            _cache.Set(DnsCache.Key(other.Key.Name, other.Key.Type), DnsResult.Found([.. other]));
        }

        return matching.Count == 0 ? DnsResult.Failed(DnsErrors.Empty, DnsErrors.Client(DnsErrors.Empty)) : DnsResult.Found(matching);
    }
}

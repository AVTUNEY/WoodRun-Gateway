using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record DnsSettings
{
    public required ImmutableArray<string> Resolver { get; init; }

    public string? HostsFile { get; init; }

    public required ImmutableArray<string> Order { get; init; }

    public double? ValidTtl { get; init; }

    public double? StaleTtl { get; init; }

    public double? CacheSize { get; init; }

    public double? NotFoundTtl { get; init; }

    public double? ErrorTtl { get; init; }

    public bool NoSync { get; init; }

    public bool NewDnsClient { get; init; }

    public required ImmutableArray<string> ResolverAddress { get; init; }

    public string? ResolverHostsFile { get; init; }

    public required ImmutableArray<string> ResolverFamily { get; init; }

    public double? ResolverValidTtl { get; init; }

    public double? ResolverStaleTtl { get; init; }

    public double? ResolverErrorTtl { get; init; }

    public double? ResolverLruCacheSize { get; init; }

    public string? ResolverMemoryCacheSize { get; init; }

    internal static DnsSettings From(ConfigurationTable values) => new()
    {
        Resolver = values.GetList("dns_resolver"),
        HostsFile = values.GetString("dns_hostsfile"),
        Order = values.GetList("dns_order"),
        ValidTtl = values.GetNumber("dns_valid_ttl"),
        StaleTtl = values.GetNumber("dns_stale_ttl"),
        CacheSize = values.GetNumber("dns_cache_size"),
        NotFoundTtl = values.GetNumber("dns_not_found_ttl"),
        ErrorTtl = values.GetNumber("dns_error_ttl"),
        NoSync = values.GetBoolean("dns_no_sync"),
        NewDnsClient = values.GetBoolean("new_dns_client"),
        ResolverAddress = values.GetList("resolver_address"),
        ResolverHostsFile = values.GetString("resolver_hosts_file"),
        ResolverFamily = values.GetList("resolver_family"),
        ResolverValidTtl = values.GetNumber("resolver_valid_ttl"),
        ResolverStaleTtl = values.GetNumber("resolver_stale_ttl"),
        ResolverErrorTtl = values.GetNumber("resolver_error_ttl"),
        ResolverLruCacheSize = values.GetNumber("resolver_lru_cache_size"),
        ResolverMemoryCacheSize = values.GetString("resolver_mem_cache_size"),
    };
}

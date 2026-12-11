using System.Collections.Immutable;
using WoodRun.Configuration.Building;

namespace WoodRun.Configuration;

public sealed record DatabaseSettings
{
    public required string Database { get; init; }

    public required PostgresSettings Postgres { get; init; }

    public required PostgresSettings PostgresReadOnly { get; init; }

    public double? TtlCleanupInterval { get; init; }

    public string? DeclarativeConfig { get; init; }

    public string? DeclarativeConfigString { get; init; }

    public double? UpdateFrequency { get; init; }

    public double? UpdatePropagation { get; init; }

    public double? CacheTtl { get; init; }

    public double? CacheNegativeTtl { get; init; }

    public double? ResurrectTtl { get; init; }

    public required ImmutableArray<string> CacheWarmupEntities { get; init; }

    public string? MemoryCacheSize { get; init; }

    internal static DatabaseSettings From(ConfigurationTable values) => new()
    {
        Database = values.GetString("database") ?? string.Empty,
        Postgres = PostgresSettings.From(values, "pg_"),
        PostgresReadOnly = PostgresSettings.From(values, "pg_ro_"),
        TtlCleanupInterval = values.GetNumber("_debug_pg_ttl_cleanup_interval"),
        DeclarativeConfig = values.GetString("declarative_config"),
        DeclarativeConfigString = values.GetString("declarative_config_string"),
        UpdateFrequency = values.GetNumber("db_update_frequency"),
        UpdatePropagation = values.GetNumber("db_update_propagation"),
        CacheTtl = values.GetNumber("db_cache_ttl"),
        CacheNegativeTtl = values.GetNumber("db_cache_neg_ttl"),
        ResurrectTtl = values.GetNumber("db_resurrect_ttl"),
        CacheWarmupEntities = values.GetList("db_cache_warmup_entities"),
        MemoryCacheSize = values.GetString("mem_cache_size"),
    };
}

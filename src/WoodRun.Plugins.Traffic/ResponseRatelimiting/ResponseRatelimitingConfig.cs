using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed record ResponseRatelimitingConfig
{
    public string HeaderName { get; init; } = ResponseRatelimitingSchema.DefaultHeaderName;

    public string LimitBy { get; init; } = "consumer";

    public string Policy { get; init; } = "local";

    public bool FaultTolerant { get; init; } = true;

    public RedisSettings Redis { get; init; } = new();

    public bool BlockOnFirstViolation { get; init; }

    public bool HideClientHeaders { get; init; }

    public IReadOnlyDictionary<string, ResponseRatelimitingPeriods> Limits { get; init; } = new Dictionary<string, ResponseRatelimitingPeriods>();
}

using WoodRun.Pdk.Redis;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed record RateLimitingConfig
{
    public double? Second { get; init; }

    public double? Minute { get; init; }

    public double? Hour { get; init; }

    public double? Day { get; init; }

    public double? Month { get; init; }

    public double? Year { get; init; }

    public string LimitBy { get; init; } = "consumer";

    public string? HeaderName { get; init; }

    public string? Path { get; init; }

    public string Policy { get; init; } = "local";

    public bool FaultTolerant { get; init; } = true;

    public RedisSettings Redis { get; init; } = new();

    public bool HideClientHeaders { get; init; }

    public double ErrorCode { get; init; } = 429;

    public string? ErrorMessage { get; init; } = "API rate limit exceeded";

    public double SyncRate { get; init; } = -1;

    public IReadOnlyList<(string Period, double Limit)> Limits() =>
        [.. new (string, double?)[] { ("second", Second), ("minute", Minute), ("hour", Hour), ("day", Day), ("month", Month), ("year", Year) }
            .Where(static pair => pair.Item2 is not null)
            .Select(static pair => (pair.Item1, pair.Item2!.Value))];
}

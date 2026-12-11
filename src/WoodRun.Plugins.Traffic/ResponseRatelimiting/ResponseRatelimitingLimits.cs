namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal static class ResponseRatelimitingLimits
{
    private const string LimitPrefix = "X-RateLimit-Limit-";
    private const string RemainingPrefix = "X-RateLimit-Remaining-";

    public static ResponseRatelimitingName[] From(ResponseRatelimitingConfig config) =>
        [.. config.Limits.Select(static limit => Name(limit.Key, limit.Value))];

    private static ResponseRatelimitingName Name(string name, ResponseRatelimitingPeriods periods) => new(
        name,
        RemainingPrefix + name,
        $"API rate limit exceeded for '{name}'",
        [.. periods.Configured().Select(limit => new ResponseRatelimitingLimit(limit.Period, limit.Limit, $"{LimitPrefix}{name}-{limit.Period}", $"{RemainingPrefix}{name}-{limit.Period}"))]);
}

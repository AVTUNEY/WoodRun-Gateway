namespace WoodRun.Plugins.Traffic.RateLimiting;

internal static class RateLimitPeriods
{
    public static long Expiration(string period) => period switch
    {
        "second" => 1,
        "minute" => 60,
        "hour" => 3600,
        "day" => 86400,
        "month" => 2592000,
        _ => 31536000,
    };

    public static long Start(string period, long nowMilliseconds)
    {
        var now = DateTimeOffset.FromUnixTimeMilliseconds(nowMilliseconds);
        var start = period switch
        {
            "second" => new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, TimeSpan.Zero),
            "minute" => new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, TimeSpan.Zero),
            "hour" => new DateTimeOffset(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero),
            "day" => new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero),
            "month" => new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero),
            _ => new DateTimeOffset(now.Year, 1, 1, 0, 0, 0, TimeSpan.Zero),
        };
        return start.ToUnixTimeMilliseconds();
    }

    public static string Header(string prefix, string period) =>
        prefix + char.ToUpperInvariant(period[0]) + period[1..];
}

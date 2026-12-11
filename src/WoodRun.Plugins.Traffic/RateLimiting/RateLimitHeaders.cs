using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal static class RateLimitHeaders
{
    public static string? Apply(PluginContext context, RateLimitingConfig config, IReadOnlyList<RateLimitUsage> usage, long now)
    {
        var stop = usage.LastOrDefault(static entry => entry.Remaining <= 0)?.Period;
        if (config.HideClientHeaders)
        {
            return stop;
        }

        var headers = new List<KeyValuePair<string, string>>();
        double? limit = null;
        var remaining = 0.0;
        var window = 0L;
        var reset = 0L;
        foreach (var entry in usage)
        {
            var currentWindow = RateLimitPeriods.Expiration(entry.Period);
            var currentRemaining = Math.Max(0, stop is null || stop == entry.Period ? entry.Remaining - 1 : entry.Remaining);
            if (limit is null || currentRemaining < remaining || (currentRemaining == remaining && currentWindow > window))
            {
                (limit, window, remaining) = (entry.Limit, currentWindow, currentRemaining);
                reset = Math.Max(1, window - ((now - RateLimitPeriods.Start(entry.Period, now)) / 1000));
            }

            headers.Add(new(RateLimitPeriods.Header("X-RateLimit-Limit-", entry.Period), LuaNumberText.Format(entry.Limit)));
            headers.Add(new(RateLimitPeriods.Header("X-RateLimit-Remaining-", entry.Period), LuaNumberText.Format(currentRemaining)));
        }

        headers.Add(new("RateLimit-Limit", LuaNumberText.Format(limit ?? 0)));
        headers.Add(new("RateLimit-Remaining", LuaNumberText.Format(remaining)));
        headers.Add(new("RateLimit-Reset", LuaNumberText.Format(reset)));
        if (stop is not null)
        {
            headers.Add(new("Retry-After", LuaNumberText.Format(reset)));
        }

        foreach (var (name, value) in headers)
        {
            context.Response.SetHeader(name, value);
        }

        return stop;
    }
}

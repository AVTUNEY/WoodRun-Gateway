using System.Globalization;

namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed record RateLimitingScope(string RouteId, string ServiceId)
{
    public const string EmptyUuid = "00000000-0000-0000-0000-000000000000";

    public string Key(string identifier, string period, long nowMilliseconds) =>
        string.Create(CultureInfo.InvariantCulture, $"ratelimit:{RouteId}:{ServiceId}:{identifier}:{RateLimitPeriods.Start(period, nowMilliseconds)}:{period}");
}

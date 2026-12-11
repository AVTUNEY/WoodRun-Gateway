namespace WoodRun.Plugins.Traffic.RateLimiting;

internal sealed record RateLimitUsage(string Period, double Limit, double Remaining);

namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed record ResponseRatelimitingLimit(string Period, double Limit, string LimitHeader, string RemainingHeader);

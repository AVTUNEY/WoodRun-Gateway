namespace WoodRun.Plugins.Traffic.ResponseRatelimiting;

internal sealed record ResponseRatelimitingName(string Name, string UpstreamHeader, string ViolationMessage, ResponseRatelimitingLimit[] Limits);

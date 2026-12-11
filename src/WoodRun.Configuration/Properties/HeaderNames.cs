using System.Collections.Frozen;

namespace WoodRun.Configuration.Properties;

internal static class HeaderNames
{
    public const string ServerTokens = "server_tokens";
    public const string LatencyTokens = "latency_tokens";
    public const string Via = "Via";
    public const string Server = "Server";
    public const string ProxyLatency = "X-WoodRun-Proxy-Latency";
    public const string ResponseLatency = "X-WoodRun-Response-Latency";
    public const string AdminLatency = "X-WoodRun-Admin-Latency";
    public const string UpstreamLatency = "X-WoodRun-Upstream-Latency";
    public const string UpstreamStatus = "X-WoodRun-Upstream-Status";
    public const string RequestId = "X-WoodRun-Request-Id";

    public static FrozenDictionary<string, string> Downstream { get; } = ByLowercaseName(
        ServerTokens, LatencyTokens, Via, Server, ProxyLatency, ResponseLatency, AdminLatency, UpstreamLatency, UpstreamStatus, RequestId);

    public static FrozenDictionary<string, string> Upstream { get; } = ByLowercaseName(RequestId);

    private static FrozenDictionary<string, string> ByLowercaseName(params string[] names) =>
        names.ToFrozenDictionary(static name => name.ToLowerInvariant(), static name => name, StringComparer.Ordinal);
}

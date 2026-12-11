namespace WoodRun.Proxy;

public static class ProxyHeaderNames
{
    public const string Via = "Via";
    public const string Server = "Server";
    public const string ProxyLatency = "X-WoodRun-Proxy-Latency";
    public const string ResponseLatency = "X-WoodRun-Response-Latency";
    public const string UpstreamLatency = "X-WoodRun-Upstream-Latency";
    public const string UpstreamStatus = "X-WoodRun-Upstream-Status";
    public const string RequestId = "X-WoodRun-Request-Id";
}

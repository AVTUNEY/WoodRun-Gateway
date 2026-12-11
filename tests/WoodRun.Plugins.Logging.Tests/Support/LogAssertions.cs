using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Logging.Tests.Support;

internal static class LogAssertions
{
    private const double ProxyLatencyLimit = 3000;
    private const double SplitMillisecond = 1;

    public static string ServerTlsVersion => OperatingSystem.IsMacOS() ? "TLSv1.2" : "TLSv1.3";

    public static void ProperLatencies(JsonNode log)
    {
        var latencies = log["latencies"]!;
        var proxy = latencies["proxy"]!.GetValue<double>();
        var gateway = latencies["gateway"]!.GetValue<double>();
        var request = latencies["request"]!.GetValue<double>();

        Assert.True(proxy < ProxyLatencyLimit, $"proxy latency {proxy}");
        Assert.True(SplitMillisecond + request >= gateway + proxy, $"request {request} < gateway {gateway} + proxy {proxy}");
    }
}

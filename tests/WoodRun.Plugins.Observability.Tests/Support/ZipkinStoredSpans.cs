using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinStoredSpans
{
    private const int LongTraceIdLength = 32;
    private const int ShortTraceIdLength = 16;

    public static JsonObject Normalize(JsonObject span)
    {
        span["traceId"] = TraceId(span["traceId"]!.GetValue<string>());
        span["name"] = span["name"]?.GetValue<string>().ToLowerInvariant();
        LowercaseServiceName(span["localEndpoint"]);
        if (span["remoteEndpoint"] is null)
        {
            span.Remove("remoteEndpoint");
        }

        LowercaseServiceName(span["remoteEndpoint"]);
        return span;
    }

    public static string TraceId(string traceId)
    {
        var lower = traceId.ToLowerInvariant();
        if (lower.Length == LongTraceIdLength && lower[..ShortTraceIdLength].All(static character => character == '0'))
        {
            return lower[ShortTraceIdLength..];
        }

        return lower.Length is < ShortTraceIdLength ? lower.PadLeft(ShortTraceIdLength, '0')
            : lower.Length is > ShortTraceIdLength and < LongTraceIdLength ? lower.PadLeft(LongTraceIdLength, '0')
            : lower;
    }

    private static void LowercaseServiceName(JsonNode? endpoint)
    {
        if (endpoint?["serviceName"] is { } name)
        {
            endpoint["serviceName"] = name.GetValue<string>().ToLowerInvariant();
        }
    }
}

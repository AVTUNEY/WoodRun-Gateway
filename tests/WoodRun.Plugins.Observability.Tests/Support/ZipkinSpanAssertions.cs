using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinSpanAssertions
{
    private const long MicrosecondsPerSecond = 1_000_000;
    private const long MaximumAgeSeconds = 5 * 60;

    public static long Now() => TimeProvider.System.GetUtcNow().ToUnixTimeMilliseconds() * 1000;

    public static JsonObject Span(IReadOnlyList<JsonObject> spans, string name) =>
        Find(spans, name) ?? throw new Xunit.Sdk.XunitException(name + " span missing");

    public static JsonObject? Find(IReadOnlyList<JsonObject> spans, string name) =>
        spans.FirstOrDefault(span => span["name"]?.GetValue<string>() == name);

    public static string Text(JsonNode? node, string name) => node![name]!.GetValue<string>();

    public static long ValidTimestamp(JsonNode? timestamp, long start)
    {
        Assert.NotNull(timestamp);
        Assert.Equal(JsonValueKind.Number, timestamp.GetValueKind());
        var value = timestamp.GetValue<long>();
        var age = (value - start) / MicrosecondsPerSecond;
        Assert.True(value >= start && age <= MaximumAgeSeconds, $"out of bounds timestamp: {value}mu (start {start})");
        return value;
    }

    public static Dictionary<string, long> Annotations(JsonNode? annotations)
    {
        var hash = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var annotation in annotations!.AsArray())
        {
            Assert.True(hash.TryAdd(Text(annotation, "value"), annotation!["timestamp"]!.GetValue<long>()), "duplicated annotation");
        }

        return hash;
    }

    public static void Invariants(JsonObject request, JsonObject proxy, int traceIdLength, long start, string serviceName, string flavor = "annotations")
    {
        Assert.Equal(Text(request, "id"), Text(proxy, "parentId"));
        Assert.Equal("SERVER", Text(request, "kind"));
        Assert.Equal(traceIdLength, Text(request, "traceId").Length);
        ValidTimestamp(request["timestamp"], start);
        if (request["duration"] is { } requestDuration && proxy["duration"] is { } proxyDuration)
        {
            Assert.True(requestDuration.GetValue<long>() >= proxyDuration.GetValue<long>());
            Assert.True(proxyDuration.GetValue<long>() >= 0);
        }

        Assert.Equal($$"""{"serviceName":"{{serviceName}}"}""", request["localEndpoint"]!.ToJsonString());
        Assert.Equal(Text(request, "name") + " (proxy)", Text(proxy, "name"));
        Assert.Equal("CLIENT", Text(proxy, "kind"));
        Assert.Equal(Text(request, "traceId"), Text(proxy, "traceId"));
        ValidTimestamp(proxy["timestamp"], start);
        if (flavor == "annotations")
        {
            AnnotationInvariants(request, proxy, start);
        }
        else
        {
            DurationTagInvariants(request, proxy);
        }
    }

    private static void AnnotationInvariants(JsonObject request, JsonObject proxy, long start)
    {
        Assert.Equal(2, request["annotations"]!.AsArray().Count);
        var requestAnnotations = Annotations(request["annotations"]);
        Assert.True(ValidTimestamp(requestAnnotations["krs"], start) <= ValidTimestamp(requestAnnotations["krf"], start));
        Assert.Equal(6, proxy["annotations"]!.AsArray().Count);
        var proxyAnnotations = Annotations(proxy["annotations"]);
        foreach (var name in new[] { "kas", "kaf", "khs", "khf", "kbs", "kbf" })
        {
            ValidTimestamp(proxyAnnotations[name], start);
        }

        Assert.True(proxyAnnotations["kas"] <= proxyAnnotations["kaf"]);
        Assert.True(proxyAnnotations["khs"] <= proxyAnnotations["khf"]);
        Assert.True(proxyAnnotations["kbs"] <= proxyAnnotations["kbf"]);
        Assert.True(proxyAnnotations["khs"] <= proxyAnnotations["kbs"]);
    }

    private static void DurationTagInvariants(JsonObject request, JsonObject proxy)
    {
        Assert.True(Number(request["tags"], "woodrun.rewrite.duration_ms") >= 0);
        Assert.True(Number(proxy["tags"], "woodrun.access.duration_ms") >= 0);
        Assert.True(Number(proxy["tags"], "woodrun.header_filter.duration_ms") >= 0);
        Assert.True(Number(proxy["tags"], "woodrun.body_filter.duration_ms") >= 0);
    }

    public static double Number(JsonNode? tags, string name) =>
        double.Parse(Text(tags, name), CultureInfo.InvariantCulture);

    private static long ValidTimestamp(long value, long start) => ValidTimestamp(JsonValue.Create(value), start);
}

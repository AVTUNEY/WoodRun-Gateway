using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Host.Tests.Plugins;

public sealed partial class OpenTelemetryTests
{
    private const string TraceId = "0af7651916cd43dd8448eb211c80319c";
    private const string SpanId = "b7ad6b7169203331";

    [Fact(DisplayName = "propagation without tracing instrumentation keeps the trace id, adds a new span and is never sampled")]
    public async Task Propagation_only_trace()
    {
        await using var bed = await StartAsync("""{"traces_endpoint":"http://127.0.0.1:4318/v1/traces","http_response_header_for_traceid":"X-Trace-Id"}""");

        using var response = await SendAsync(bed, ("traceparent", $"00-{TraceId}-{SpanId}-01"));
        var headers = await UpstreamHeadersAsync(response);

        var match = W3c().Match(headers["traceparent"]!.GetValue<string>());
        Assert.True(match.Success);
        Assert.Equal(TraceId, match.Groups["trace"].Value);
        Assert.NotEqual(SpanId, match.Groups["span"].Value);
        Assert.Equal("00", match.Groups["flags"].Value);
        Assert.Equal(TraceId, response.Headers.GetValues("X-Trace-Id").Single());
    }

    [Fact(DisplayName = "a new trace is started when no context is found")]
    public async Task New_trace_without_context()
    {
        await using var bed = await StartAsync("""{"traces_endpoint":"http://127.0.0.1:4318/v1/traces","http_response_header_for_traceid":"X-Trace-Id"}""");

        using var response = await SendAsync(bed);
        var match = W3c().Match((await UpstreamHeadersAsync(response))["traceparent"]!.GetValue<string>());

        Assert.True(match.Success);
        Assert.Equal(match.Groups["trace"].Value, response.Headers.GetValues("X-Trace-Id").Single());
    }

    [Fact(DisplayName = "b3 single header keeps its format and records the incoming span as parent")]
    public async Task Preserves_b3_single()
    {
        await using var bed = await StartAsync("""{"traces_endpoint":"http://127.0.0.1:4318/v1/traces"}""");

        using var response = await SendAsync(bed, ("b3", $"{TraceId}-{SpanId}-1"));
        var b3 = (await UpstreamHeadersAsync(response))["b3"]!.GetValue<string>();

        Assert.Matches($"^{TraceId}-[0-9a-f]{{16}}-0-{SpanId}$", b3);
    }

    [Fact(DisplayName = "only a logs endpoint leaves tracing headers untouched")]
    public async Task Logs_only_does_not_propagate()
    {
        await using var bed = await StartAsync("""{"logs_endpoint":"http://127.0.0.1:4318/v1/logs","http_response_header_for_traceid":"X-Trace-Id"}""");

        using var response = await SendAsync(bed);
        var headers = await UpstreamHeadersAsync(response);

        Assert.Null(headers["traceparent"]);
        Assert.False(response.Headers.Contains("X-Trace-Id"));
    }

    private static Task<PluginTestBed> StartAsync(string config) => PluginTestBed.StartBundledAsync(port => $$"""
        {"_format_version":"3.0","services":[{"name":"s","url":"http://127.0.0.1:{{port}}","routes":[{"name":"r","paths":["/"]}]}],
         "plugins":[{"name":"opentelemetry","config":{{config}}}]}
        """);

    private static async Task<HttpResponseMessage> SendAsync(PluginTestBed bed, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        return await bed.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonObject> UpstreamHeadersAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!["headers"]!.AsObject();

    [GeneratedRegex("^00-(?<trace>[0-9a-f]{32})-(?<span>[0-9a-f]{16})-(?<flags>[0-9a-f]{2})$")]
    private static partial Regex W3c();
}

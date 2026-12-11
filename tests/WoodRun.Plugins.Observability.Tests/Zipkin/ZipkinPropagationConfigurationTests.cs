using System.Globalization;
using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinPropagationConfigurationTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server propagation configuration ";
    private const int TraceIdBytes = 16;

    public static TheoryData<int> ByteCounts => [8, 16];

    [Theory(DisplayName = Prefix + "ignores incoming headers and uses default type")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Ignores_incoming_headers(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var traceId = ZipkinIds.TraceId(TraceIdBytes);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.IgnoreHost, "/", ("x-b3-sampled", "1"), ("x-b3-traceid", traceId));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var traceparent = response.UpstreamHeader("traceparent");
        Assert.NotNull(traceparent);
        Assert.DoesNotMatch($"00-{traceId}-[0-9a-f]+-01", traceparent);
    }

    [Theory(DisplayName = Prefix + "propagates w3c tracing headers + incoming format (preserve + w3c)")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Propagates_w3c_and_incoming_format(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var b3 = $"{ZipkinIds.TraceId(TraceIdBytes)}-{ZipkinIds.SpanId()}-1-{ZipkinIds.SpanId()}";
        var traceId = b3[..(TraceIdBytes * 2)];

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.W3cHost, "/", ("b3", b3));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"00-{traceId}-[0-9a-f]+-01", response.UpstreamHeader("traceparent"));
        Assert.NotEqual(b3, response.UpstreamHeader("b3"));
        Assert.Matches($"{traceId}-[0-9a-f]+-1-[0-9a-f]+", response.UpstreamHeader("b3"));
    }

    [Theory(DisplayName = Prefix + "propagates datadog tracing headers with datadog headers in client request")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Propagates_incoming_datadog_headers(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("x-datadog-trace-id", "1234567890"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("1234567890", response.UpstreamHeader("x-datadog-trace-id"));
        Assert.True(decimal.TryParse(response.UpstreamHeader("x-datadog-parent-id"), CultureInfo.InvariantCulture, out _));
    }

    [Theory(DisplayName = Prefix + "propagates datadog tracing headers without datadog headers in client request")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Injects_datadog_headers(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.DatadogHost, "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.True(decimal.TryParse(response.UpstreamHeader("x-datadog-trace-id"), CultureInfo.InvariantCulture, out _));
        Assert.True(decimal.TryParse(response.UpstreamHeader("x-datadog-parent-id"), CultureInfo.InvariantCulture, out _));
    }

    [Theory(DisplayName = Prefix + "propagates instana tracing headers with instana headers in client request")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Propagates_incoming_instana_headers(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var traceId = ZipkinIds.TraceId(TraceIdBytes);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("x-instana-t", traceId), ("x-instana-s", ZipkinIds.SpanId()));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(traceId, response.UpstreamHeader("x-instana-t"));
    }

    [Theory(DisplayName = Prefix + "propagates instana tracing headers without instana headers in client request")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Injects_instana_headers(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.InstanaHost, "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.NotNull(response.UpstreamHeader("x-instana-t"));
        Assert.NotNull(response.UpstreamHeader("x-instana-s"));
    }

    [Theory(DisplayName = Prefix + "clears non-propagated headers when configured to do so")]
    [MemberData(nameof(ByteCounts))]
    public async Task Clears_non_propagated_headers(int byteCount)
    {
        var zipkin = await fixture.StartAsync(byteCount, ZipkinIntegrationFixture.NewPropagation);
        var (traceId, parentId) = (ZipkinIds.TraceId(TraceIdBytes), ZipkinIds.SpanId());

        var response = await zipkin.GetAsync(
            ZipkinIntegrationConfig.ClearHost,
            "/",
            ("traceparent", $"00-{traceId}-{parentId}-01"),
            ("ot-tracer-traceid", traceId),
            ("ot-tracer-spanid", parentId),
            ("ot-tracer-sampled", "1"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Matches($"00-{traceId}-[0-9a-f]+-01", response.UpstreamHeader("traceparent"));
        Assert.Null(response.UpstreamHeader("ot-tracer-traceid"));
        Assert.Null(response.UpstreamHeader("ot-tracer-spanid"));
        Assert.Null(response.UpstreamHeader("ot-tracer-sampled"));
    }

    [Theory(DisplayName = Prefix + "does not preserve incoming header type if preserve is not specified")]
    [MemberData(nameof(ByteCounts))]
    public async Task Does_not_preserve_without_preserve(int byteCount)
    {
        var zipkin = await fixture.StartAsync(byteCount, ZipkinIntegrationFixture.NewPropagation);
        var traceId = ZipkinIds.TraceId(TraceIdBytes);
        var b3 = $"{traceId}-{ZipkinIds.SpanId()}-1-{ZipkinIds.SpanId()}";

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.NoPreserveHost, "/", ("b3", b3));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(b3, response.UpstreamHeader("b3"));
        Assert.Matches($"00-{traceId}-[0-9a-f]+-01", response.UpstreamHeader("traceparent"));
    }
}

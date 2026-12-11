using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Observability.Tests.Support;
using static WoodRun.Plugins.Observability.Tests.Support.ZipkinSpanAssertions;

namespace WoodRun.Plugins.Observability.Tests.Zipkin;

public sealed class ZipkinIntegrationTests(ZipkinIntegrationFixture fixture) : IClassFixture<ZipkinIntegrationFixture>
{
    private const string Prefix = "http integration tests with zipkin server ";

    [Theory(DisplayName = Prefix + "generates spans, tags and annotations for regular requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Generates_spans_for_regular_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var start = Now();
        var since = zipkin.Collector.Mark();

        var response = await zipkin.GetAsync(ZipkinIntegrationConfig.RouteHost, "/", ("x-b3-sampled", "1"), ("zipkin-tags", "foo=bar; baz=qux"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinConfigs.HttpService, 3, since);
        var balancer = Span(spans, "get (balancer try 1)");
        var request = Span(spans, "get");
        var proxy = Span(spans, "get (proxy)");
        Invariants(request, proxy, byteCount * 2, start, "woodrun");
        AssertRequestTags(request, """{"http.method":"GET","http.path":"/","http.status_code":"200","http.protocol":"HTTP/1.1","http.host":"http-route","lc":"woodrun","static":"ok","foo":"bar","baz":"qux"}""");
        AssertClientEndpoint(request);
        var service = ZipkinConfigs.HttpService;
        Assert.Equal("http-route-main", Text(proxy["tags"], "woodrun.route_name"));
        Assert.Equal("127.0.0.1", Text(proxy["tags"], "peer.hostname"));
        var remote = $$"""{"serviceName":"{{service}}","port":{{zipkin.Upstream.Port}},"ipv4":"127.0.0.1"}""";
        Assert.Equal(remote, proxy["remoteEndpoint"]!.ToJsonString());
        AssertBalancerSpan(balancer, request, remote, Text(proxy["tags"], "woodrun.route"), "http-route-main", service);
    }

    [Theory(DisplayName = Prefix + "generates spans, tags and annotations for regular requests (#grpc)")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Generates_spans_for_grpc_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var start = Now();
        var since = zipkin.Collector.Mark();

        Assert.Equal("0", await ZipkinRequests.GrpcAsync(zipkin.Gateway.Grpc, ZipkinIntegrationConfig.GrpcHost, ("x-b3-sampled", "1")));

        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinIntegrationConfig.GrpcService, 3, since);
        var balancer = Span(spans, "post (balancer try 1)");
        var request = Span(spans, "post");
        var proxy = Span(spans, "post (proxy)");
        Invariants(request, proxy, byteCount * 2, start, "woodrun");
        AssertRequestTags(request, """{"http.method":"POST","http.path":"/hello.HelloService/SayHello","http.status_code":"200","http.protocol":"HTTP/2","http.host":"grpc-route","lc":"woodrun","static":"ok"}""");
        AssertClientEndpoint(request);
        Assert.Equal("grpc-route-main", Text(proxy["tags"], "woodrun.route_name"));
        Assert.Equal("127.0.0.1", Text(proxy["tags"], "peer.hostname"));
        var remote = $$"""{"serviceName":"{{ZipkinIntegrationConfig.GrpcService}}","port":{{zipkin.GrpcUpstream.Port}},"ipv4":"127.0.0.1"}""";
        Assert.Equal(remote, proxy["remoteEndpoint"]!.ToJsonString());
        ValidTimestamp(balancer["timestamp"], start);
        AssertBalancerSpan(balancer, request, remote, Text(proxy["tags"], "woodrun.route"), "grpc-route-main", ZipkinIntegrationConfig.GrpcService);
    }

    [Theory(DisplayName = Prefix + "generates spans, tags and annotations for regular #stream requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Generates_spans_for_stream_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var start = Now();
        var since = zipkin.Collector.Mark();

        Assert.Equal("hello\n", await ZipkinRequests.StreamExchangeAsync(zipkin.Gateway.Stream, "hello\n"));

        var spans = await zipkin.Collector.ServiceTraceAsync(ZipkinIntegrationConfig.TcpService, 3, since);
        var balancer = Span(spans, "stream (balancer try 1)");
        var request = Span(spans, "stream");
        var proxy = Span(spans, "stream (proxy)");
        Assert.Equal(Text(request, "id"), Text(proxy, "parentId"));
        Assert.Equal("SERVER", Text(request, "kind"));
        ValidTimestamp(request["timestamp"], start);
        Assert.True(request["duration"]!.GetValue<long>() >= proxy["duration"]!.GetValue<long>());
        Assert.Null(request["annotations"]);
        Assert.Equal("""{"serviceName":"woodrun"}""", request["localEndpoint"]!.ToJsonString());
        AssertRequestTags(request, """{"lc":"woodrun","static":"ok"}""");
        AssertClientEndpoint(request);
        Assert.Equal("CLIENT", Text(proxy, "kind"));
        ValidTimestamp(proxy["timestamp"], start);
        Assert.Equal(2, proxy["annotations"]!.AsArray().Count);
        var annotations = Annotations(proxy["annotations"]);
        Assert.True(ValidTimestamp(JsonValue.Create(annotations["kps"]), start) <= ValidTimestamp(JsonValue.Create(annotations["kpf"]), start));
        var route = Text(proxy["tags"], "woodrun.route");
        var service = Text(proxy["tags"], "woodrun.service");
        Assert.Equal(Sorted(JsonNode.Parse($$"""{"woodrun.service":"{{service}}","woodrun.service_name":"tcp-service","woodrun.route":"{{route}}","woodrun.route_name":"tcp-route-main","peer.hostname":"127.0.0.1"}""")), Sorted(proxy["tags"]));
        var remote = $$"""{"serviceName":"tcp-service","port":{{zipkin.StreamEcho.Port}},"ipv4":"127.0.0.1"}""";
        Assert.Equal(remote, proxy["remoteEndpoint"]!.ToJsonString());
        AssertBalancerSpan(balancer, request, remote, route, "tcp-route-main", ZipkinIntegrationConfig.TcpService);
    }

    [Theory(DisplayName = Prefix + "generates spans, tags and annotations for non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Generates_spans_for_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var traceId = ZipkinIds.TraceId(byteCount);
        var start = Now();

        var response = await zipkin.GetAsync(null, "/foobar", ("x-b3-traceid", traceId), ("x-b3-sampled", "1"), ("zipkin-tags", "error = true"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        var request = Span(spans, "get");
        var proxy = Span(spans, "get (proxy)");
        Invariants(request, proxy, traceId.Length, start, "woodrun");
        AssertRequestTags(request, """{"http.method":"GET","http.path":"/foobar","http.status_code":"404","http.protocol":"HTTP/1.1","http.host":"127.0.0.1","lc":"woodrun","static":"ok","error":"true"}""");
        AssertClientEndpoint(request);
        Assert.Null(proxy["tags"]);
        Assert.Null(proxy["remoteEndpoint"]);
        Assert.Equal("""{"serviceName":"woodrun"}""", proxy["localEndpoint"]!.ToJsonString());
    }

    [Theory(DisplayName = Prefix + "propagates b3 headers for non-matched requests")]
    [MemberData(nameof(ZipkinIntegrationFixture.Variants), MemberType = typeof(ZipkinIntegrationFixture))]
    public async Task Propagates_b3_headers_for_non_matched_requests(int byteCount, string propagation)
    {
        var zipkin = await fixture.StartAsync(byteCount, propagation);
        var traceId = ZipkinIds.TraceId(byteCount);

        var response = await zipkin.GetAsync(null, "/foobar", ("x-b3-traceid", traceId), ("x-b3-sampled", "1"));

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        var spans = await zipkin.Collector.TraceAsync(traceId, 2);
        Assert.Null(Find(spans, "get (balancer try 1)"));
        Assert.Equal(traceId, Text(Span(spans, "get (proxy)"), "traceId"));
        Assert.Equal(traceId, Text(Span(spans, "get"), "traceId"));
    }

    private static void AssertRequestTags(JsonObject request, string expected)
    {
        var tags = request["tags"]!.AsObject();
        Assert.Matches("^[0-9a-f-]+$", Text(tags, "woodrun.node.id"));
        tags.Remove("woodrun.node.id");
        Assert.Equal(Sorted(JsonNode.Parse(expected)), Sorted(tags));
    }

    private static void AssertClientEndpoint(JsonObject request)
    {
        var port = request["remoteEndpoint"]!["port"]!.GetValue<int>();
        Assert.Equal($$"""{"port":{{port}},"ipv4":"127.0.0.1"}""", request["remoteEndpoint"]!.ToJsonString());
    }

    private static void AssertBalancerSpan(JsonObject balancer, JsonObject request, string remote, string routeId, string routeName, string serviceName)
    {
        Assert.Equal(Text(request, "id"), Text(balancer, "parentId"));
        Assert.Equal(Text(request, "name") + " (balancer try 1)", Text(balancer, "name"));
        Assert.True(balancer["timestamp"]!.GetValue<long>() > 0);
        Assert.Equal(remote, balancer["remoteEndpoint"]!.ToJsonString());
        Assert.Equal("""{"serviceName":"woodrun"}""", balancer["localEndpoint"]!.ToJsonString());
        var serviceId = Text(balancer["tags"], "woodrun.service");
        Assert.Equal(
            Sorted(JsonNode.Parse($$"""{"woodrun.balancer.try":"1","woodrun.route":"{{routeId}}","woodrun.route_name":"{{routeName}}","woodrun.service":"{{serviceId}}","woodrun.service_name":"{{serviceName}}"}""")),
            Sorted(balancer["tags"]));
    }

    private static string Sorted(JsonNode? node) =>
        string.Join(',', node!.AsObject().OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => pair.Key + "=" + pair.Value!.ToJsonString()));
}

using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Datadog;

public sealed class DatadogRoutingTests
{
    private const string HostVariable = "WOODRUN_DATADOG_AGENT_HOST_TEST";

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics over UDP #grpc")]
    public async Task Logs_grpc_metrics()
    {
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartGrpcAsync();
        var route = $$"""{"id":"{{StatsdDeclarative.RouteId(1)}}","protocols":["grpc"],"paths":["/hello.HelloService/"],"plugins":[{{StatsdDeclarative.KeyAuth}},{{StatsdDeclarative.Plugin("datadog", "{}", server.Port)}}]}""";
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(1), "grpc", $"grpc://127.0.0.1:{upstream.Port}", route);
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(DatadogScenario.Username, DatadogScenario.CustomId, [service]));

        Assert.Equal("0", await StatsdRequests.GrpcAsync(gateway.Grpc, "grpc.test", ("apikey", StatsdDeclarative.ApiKey)));

        DatadogScenario.AssertDefaultMetrics(await server.CollectExactlyAsync(DatadogScenario.DefaultMetricsCount), "woodrun", "name:grpc,status:200,consumer:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) should not return a runtime error (regression)")]
    public async Task Unmatched_requests_do_not_break_logging()
    {
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartHttpAsync();
        var metrics = """{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1}]}""";
        var route = StatsdDeclarative.Route(StatsdDeclarative.RouteId(3), "datadog3.test", StatsdDeclarative.Plugin("datadog", metrics, server.Port));
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(3), "dd3", $"http://127.0.0.1:{upstream.Port}", route);
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(DatadogScenario.Username, DatadogScenario.CustomId, [service]));

        Assert.Equal(HttpStatusCode.NotFound, (await StatsdRequests.GetAsync(gateway.Proxy, "fakedns.test", "/NonMatch")).Status);
        Assert.Equal(HttpStatusCode.OK, (await StatsdRequests.GetAsync(gateway.Proxy, "datadog3.test", "/status/200")).Status);

        Assert.Equal("woodrun.request.count:1|c|#name:dd3,status:200", Assert.Single(await server.CollectExactlyAsync(1)));
    }

    [Fact(DisplayName = "Plugin: datadog (log) referenceable fields works")]
    public async Task Resolves_referenced_host()
    {
        Environment.SetEnvironmentVariable(HostVariable, "127.0.0.1");
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartHttpAsync();
        var plugin = StatsdDeclarative.Plugin("datadog", """{"host":"{vault://env/woodrun-datadog-agent-host-test}","queue_size":2}""", server.Port);
        var route = $$"""{"id":"{{StatsdDeclarative.RouteId(8)}}","hosts":["datadog8.test"],"paths":["/test_schema"],"plugins":[{{plugin}}]}""";
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(8), "dd8", $"http://127.0.0.1:{upstream.Port}", route);
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(DatadogScenario.Username, DatadogScenario.CustomId, [service]));

        Assert.Equal(HttpStatusCode.OK, (await StatsdRequests.GetAsync(gateway.Proxy, "datadog8.test", "/test_schema")).Status);

        DatadogScenario.AssertDefaultMetrics(await server.CollectExactlyAsync(DatadogScenario.DefaultMetricsCount), "woodrun", "name:dd8,status:200,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) datadog plugin is triggered for serviceless routes")]
    public async Task Logs_serviceless_routes()
    {
        await using var server = new StatsdMetricServer();
        var termination = """{"name":"request-termination","config":{"status_code":200,"message":"OK"}}""";
        var route = $$"""{"id":"{{StatsdDeclarative.RouteId(9)}}","paths":["/serviceless"],"plugins":[{{StatsdDeclarative.Plugin("datadog", """{"queue_size":2}""", server.Port)}},{{termination}}]}""";
        await using var gateway = await StatsdGateway.StartAsync(StatsdDeclarative.Config(DatadogScenario.Username, DatadogScenario.CustomId, [], routes: route));

        var (status, body) = await StatsdRequests.GetAsync(gateway.Proxy, null, "/serviceless");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"message":"OK"}""", body);
        var metrics = await server.CollectExactlyAsync(DatadogScenario.DefaultMetricsCount);
        Assert.All(metrics, static metric => Assert.Contains("|#name:,", metric, StringComparison.Ordinal));
        StatsdLines.Contains(metrics, "woodrun.request.count:1|c|#name:,status:200,app:woodrun");
        StatsdLines.Contains(metrics, "woodrun.upstream_latency:-1|ms|#name:,status:200,app:woodrun");
        StatsdLines.Contains(metrics, "woodrun.gateway_latency:{d*}|ms|#name:,status:200,app:woodrun");
    }
}

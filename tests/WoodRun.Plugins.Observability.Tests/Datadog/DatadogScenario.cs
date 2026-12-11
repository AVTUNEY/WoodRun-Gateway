using System.Net;
using WoodRun.Plugins.Observability.Datadog;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Datadog;

internal sealed record DatadogScenario(string Config, string ServiceName, bool KeyAuth = true, bool UseAgent = false)
{
    public const string Username = "foo";
    public const string CustomId = "bar";
    public const int DefaultMetricsCount = 6;

    public string Host => ServiceName.Replace("dd", "datadog", StringComparison.Ordinal) + ".test";

    public async Task<IReadOnlyList<string>> RunAsync(int count)
    {
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartHttpAsync();
        var agent = UseAgent ? new DatadogAgent("127.0.0.1", server.Port) : null;
        await using var gateway = await StatsdGateway.StartAsync(Declarative(upstream.Port, server.Port), datadogAgent: agent);

        var query = KeyAuth ? "?apikey=" + StatsdDeclarative.ApiKey : "";
        var (status, _) = await StatsdRequests.GetAsync(gateway.Proxy, Host, "/status/200" + query);

        Assert.Equal(HttpStatusCode.OK, status);
        return await server.CollectExactlyAsync(count);
    }

    public static void AssertDefaultMetrics(IReadOnlyList<string> metrics, string prefix, string tags)
    {
        Assert.Equal(DefaultMetricsCount, metrics.Count);
        StatsdLines.Contains(metrics, $"{prefix}.request.count:1|c|#{tags}");
        StatsdLines.Contains(metrics, $"{prefix}.latency:{{d+}}|ms|#{tags}");
        StatsdLines.Contains(metrics, $"{prefix}.request.size:{{d+}}|ms|#{tags}");
        StatsdLines.Contains(metrics, $"{prefix}.response.size:{{d+}}|ms|#{tags}");
        StatsdLines.Contains(metrics, $"{prefix}.upstream_latency:{{d+}}|ms|#{tags}");
        StatsdLines.Contains(metrics, $"{prefix}.gateway_latency:{{d*}}|ms|#{tags}");
    }

    private string Declarative(int upstreamPort, int metricsPort)
    {
        var plugin = StatsdDeclarative.Plugin("datadog", Config, metricsPort);
        string[] plugins = KeyAuth ? [StatsdDeclarative.KeyAuth, plugin] : [plugin];
        var route = StatsdDeclarative.Route(StatsdDeclarative.RouteId(1), Host, plugins);
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(1), ServiceName, $"http://127.0.0.1:{upstreamPort}", route);
        return StatsdDeclarative.Config(Username, CustomId, [service]);
    }
}

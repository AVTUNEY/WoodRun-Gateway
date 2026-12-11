using System.Net;
using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class RoutingScenarios
{
    private const string Requirement = "1";
    private const int DeclaredPort = 80;

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness) =>
    [
        await ConnectsToChosenEndpointAsync(harness),
        await FollowsBalancerAcrossPoolsAsync(harness),
        await NaiveServiceHostReusesWrongEndpointAsync(harness),
    ];

    private static ServiceDefinition ApiService => new(ServiceProtocols.Http, SpikeHarness.ApiHost, DeclaredPort);

    private static async Task<ScenarioResult> ConnectsToChosenEndpointAsync(SpikeHarness harness)
    {
        var target = harness.Upstreams.PlainA;
        var result = await harness.SendAsync(ApiService, target, "/echo");
        return ScenarioResult.Compare(
            "R1",
            Requirement,
            "service host api.example.test (no DNS) → balancer picks 127.0.0.1:A",
            $"200 port={target.Port}",
            $"{result.StatusCode} port={result.Header(EchoHeaders.Port)}");
    }

    private static async Task<ScenarioResult> FollowsBalancerAcrossPoolsAsync(SpikeHarness harness)
    {
        IPEndPoint[] targets = [harness.Upstreams.PlainA, harness.Upstreams.PlainB, harness.Upstreams.PlainA, harness.Upstreams.PlainB];
        var results = await SendSequentiallyAsync(harness, targets, UpstreamUriMode.PoolKeyHost);
        var reused = results[0].Header(EchoHeaders.Connection) == results[2].Header(EchoHeaders.Connection);
        return ScenarioResult.Compare(
            "R2",
            Requirement,
            "pool-key URI, balancer alternates A,B,A,B",
            $"ports={Ports(targets)} reuse=True",
            $"ports={ObservedPorts(results)} reuse={reused}");
    }

    private static async Task<ScenarioResult> NaiveServiceHostReusesWrongEndpointAsync(SpikeHarness harness)
    {
        IPEndPoint[] targets = [harness.Upstreams.PlainA, harness.Upstreams.PlainB];
        var results = await SendSequentiallyAsync(harness, targets, UpstreamUriMode.NaiveServiceHost);
        return ScenarioResult.Compare(
            "R3*",
            Requirement,
            "negative control: URI = service host, balancer picks A then B",
            $"ports={Ports([targets[0], targets[0]])} (2nd request wrongly reuses A)",
            $"ports={ObservedPorts(results)} (2nd request wrongly reuses A)");
    }

    private static async Task<List<ForwardResult>> SendSequentiallyAsync(SpikeHarness harness, IPEndPoint[] targets, UpstreamUriMode mode)
    {
        var results = new List<ForwardResult>();
        foreach (var target in targets)
        {
            results.Add(await harness.SendAsync(ApiService, target, "/echo", mode));
        }

        return results;
    }

    private static string Ports(IEnumerable<IPEndPoint> targets) => string.Join(',', targets.Select(static target => target.Port));

    private static string ObservedPorts(IEnumerable<ForwardResult> results) =>
        string.Join(',', results.Select(static result => result.Header(EchoHeaders.Port)));
}

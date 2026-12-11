using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class PoolingScenarios
{
    private const string Requirement = "5";
    private const string ConnectionPattern = "conns=x,y,x,y";

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness)
    {
        var port = harness.Upstreams.Tls.Port;
        var api = new ServiceDefinition(ServiceProtocols.Https, SpikeHarness.ApiHost, port);
        var other = api with { Host = SpikeHarness.OtherHost };
        var apiVerified = api with { TlsVerify = true };
        return
        [
            await CheckAlternatingAsync(harness, "P1", "pool-key URI: services api/other on same IP:port, A,B,A,B", [api, other, api, other], UpstreamUriMode.PoolKeyHost),
            await CheckAlternatingAsync(harness, "P2", "handler-owned TLS (https://IP + Host): A,B,A,B", [api, other, api, other], UpstreamUriMode.HandlerTls),
            await CheckAlternatingAsync(harness, "P3", "pool-key URI: same SNI, tls_verify on/off/on/off", [apiVerified, api, apiVerified, api], UpstreamUriMode.PoolKeyHost),
            await CheckNaiveEndpointAsync(harness, api, other),
        ];
    }

    private static async Task<ScenarioResult> CheckAlternatingAsync(
        SpikeHarness harness,
        string id,
        string scenario,
        ServiceDefinition[] services,
        UpstreamUriMode mode)
    {
        var results = await SendAllAsync(harness, services, mode);
        var expectedSnis = string.Join(',', services.Select(static service => service.Host));
        return ScenarioResult.Compare(
            id,
            Requirement,
            scenario,
            $"SNI={expectedSnis} {ConnectionPattern}",
            $"SNI={Snis(results)} {ConnectionShape(results)}");
    }

    private static async Task<ScenarioResult> CheckNaiveEndpointAsync(SpikeHarness harness, ServiceDefinition api, ServiceDefinition other)
    {
        var results = await SendAllAsync(harness, [api, other], UpstreamUriMode.NaiveEndpointOnly);
        return ScenarioResult.Compare(
            "P4*",
            Requirement,
            "negative control: URI = target IP:port only, callback TLS, services api then other",
            $"SNI={SpikeHarness.ApiHost},{SpikeHarness.ApiHost} (2nd wrongly reuses api TLS session)",
            $"SNI={Snis(results)} (2nd wrongly reuses api TLS session)");
    }

    private static async Task<List<ForwardResult>> SendAllAsync(SpikeHarness harness, ServiceDefinition[] services, UpstreamUriMode mode)
    {
        var results = new List<ForwardResult>();
        foreach (var service in services)
        {
            results.Add(await harness.SendAsync(service, harness.Upstreams.Tls, "/echo", mode));
        }

        return results;
    }

    private static string Snis(IEnumerable<ForwardResult> results) =>
        string.Join(',', results.Select(static result => result.Header(EchoHeaders.Sni)));

    private static string ConnectionShape(List<ForwardResult> results)
    {
        var names = new Dictionary<string, char>(StringComparer.Ordinal);
        var shape = results.Select(result =>
        {
            var connection = result.Header(EchoHeaders.Connection);
            if (!names.TryGetValue(connection, out var name))
            {
                name = (char)('x' + names.Count);
                names[connection] = name;
            }

            return name;
        });
        return $"conns={string.Join(',', shape)}";
    }
}

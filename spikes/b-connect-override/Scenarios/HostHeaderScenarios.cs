using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class HostHeaderScenarios
{
    private const string Requirement = "2";
    private const int DefaultPort = 80;
    private const int CustomPort = 8080;

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness) =>
    [
        await CheckHostAsync(harness, "H1", "preserve_host=false, service port 80", new(ServiceProtocols.Http, SpikeHarness.ApiHost, DefaultPort), SpikeHarness.ApiHost),
        await CheckHostAsync(harness, "H2", "preserve_host=false, service port 8080", new(ServiceProtocols.Http, SpikeHarness.ApiHost, CustomPort), $"{SpikeHarness.ApiHost}:{CustomPort}"),
        await CheckHostAsync(harness, "H3", "preserve_host=true, client Host client.example.test:9000", new(ServiceProtocols.Http, SpikeHarness.ApiHost, DefaultPort) { PreserveHost = true }, SpikeHarness.ClientHost),
    ];

    private static async Task<ScenarioResult> CheckHostAsync(
        SpikeHarness harness,
        string id,
        string scenario,
        ServiceDefinition service,
        string expectedHost)
    {
        var target = harness.Upstreams.PlainA;
        var result = await harness.SendAsync(service, target, "/echo");
        return ScenarioResult.Compare(
            id,
            Requirement,
            $"{scenario}; connect 127.0.0.1:A",
            $"Host={expectedHost} port={target.Port}",
            $"Host={result.Header(EchoHeaders.Host)} port={result.Header(EchoHeaders.Port)}");
    }
}

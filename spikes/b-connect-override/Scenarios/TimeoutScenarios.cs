using System.Globalization;
using System.Net;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class TimeoutScenarios
{
    private const string Requirement = "4";
    private const double ToleranceMs = 100;
    private const string Succeeded = "ok";
    private const long StalledBodyBytes = 256L * 1024 * 1024;
    private static readonly IPEndPoint _blackhole = new(IPAddress.Parse("10.255.255.1"), 81);

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness)
    {
        var service = new ServiceDefinition(ServiceProtocols.Http, SpikeHarness.ApiHost, 80);
        var connect = await harness.SendAsync(service with { ConnectTimeoutMs = 500 }, _blackhole, "/echo");
        var shortRead = harness.SendAsync(service with { ReadTimeoutMs = 500 }, harness.Upstreams.PlainA, "/sleep/1500");
        var longRead = harness.SendAsync(service with { ReadTimeoutMs = 2000 }, harness.Upstreams.PlainA, "/sleep/1000");
        await Task.WhenAll(shortRead, longRead);
        var midBody = await harness.SendAsync(service with { ReadTimeoutMs = 500 }, harness.Upstreams.PlainA, "/drip/2000");
        var write = await harness.SendAsync(service with { WriteTimeoutMs = 500, ReadTimeoutMs = 5000 }, harness.Upstreams.PlainA, "/stall-body/10000", bodyLength: StalledBodyBytes);
        var connectAboveRead = await harness.SendAsync(service with { ConnectTimeoutMs = 1000, ReadTimeoutMs = 300 }, _blackhole, "/echo");
        return
        [
            Timing("O1", "connect_timeout=500, target 10.255.255.1:81 (SYN blackhole)", 500, nameof(UpstreamTimeoutKind.Connect), connect),
            Timing("O2", "read_timeout=500, upstream sleeps 1500 before headers (concurrent with O3)", 500, ForwardResult.ReadTimeout, await shortRead),
            Timing("O3", "read_timeout=2000, upstream sleeps 1000, same handler, concurrent with O2", 1000, Succeeded, await longRead),
            Timing("O4", "read_timeout=500, upstream sends 1st chunk then stalls 2000", 500, ForwardResult.ReadTimeout, midBody),
            Timing("O5", "write_timeout=500, read_timeout=5000, upstream never reads 256 MB body", 500, nameof(UpstreamTimeoutKind.Write), write),
            Timing("O6*", "limitation: connect_timeout=1000 > read_timeout=300, blackhole", 300, ForwardResult.ReadTimeout, connectAboveRead),
        ];
    }

    private static ScenarioResult Timing(string id, string scenario, double expectedMs, string expectedOutcome, ForwardResult result)
    {
        var outcome = result.Error == Yarp.ReverseProxy.Forwarder.ForwarderError.None ? Succeeded : result.Failure;
        var withinTolerance = Math.Abs(result.ElapsedMs - expectedMs) <= ToleranceMs;
        var observed = string.Create(
            CultureInfo.InvariantCulture,
            $"{result.ElapsedMs:F0} ms, {outcome} (status {result.StatusCode}, {result.Error})");
        var expected = string.Create(CultureInfo.InvariantCulture, $"{expectedMs:F0}±{ToleranceMs:F0} ms, {expectedOutcome}");
        return new ScenarioResult(id, Requirement, scenario, expected, observed, withinTolerance && outcome == expectedOutcome);
    }
}

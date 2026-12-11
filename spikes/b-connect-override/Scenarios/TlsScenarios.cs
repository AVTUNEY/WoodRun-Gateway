using System.Security.Authentication;
using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class TlsScenarios
{
    private const string Requirement = "3";
    private const string WrongHost = "evil.example.test:8443";
    private const int TlsDefaultPort = 443;

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness)
    {
        var port = harness.Upstreams.Tls.Port;
        var api = new ServiceDefinition(ServiceProtocols.Https, SpikeHarness.ApiHost, port);
        var apiHost = $"{SpikeHarness.ApiHost}:{port}";
        return
        [
            await CheckSniAsync(harness, "T1", "https, preserve_host=false", api, UpstreamUriMode.PoolKeyHost, SpikeHarness.ApiHost, apiHost),
            await CheckSniAsync(harness, "T2", "https, preserve_host=true, client Host other.example.test:8443", api with { PreserveHost = true }, UpstreamUriMode.PoolKeyHost, SpikeHarness.OtherHost, "other.example.test:8443", "other.example.test:8443"),
            await CheckSniAsync(harness, "T3", "https, service host is IP 127.0.0.1", api with { Host = "127.0.0.1" }, UpstreamUriMode.PoolKeyHost, EchoHeaders.NoSni, $"127.0.0.1:{port}"),
            await CheckSniAsync(harness, "T4", "https, service port 443 (connect to real port)", api with { Port = TlsDefaultPort }, UpstreamUriMode.PoolKeyHost, SpikeHarness.ApiHost, SpikeHarness.ApiHost),
            await CheckSniAsync(harness, "T5", "handler-owned TLS: https://IP URI + Host header", api, UpstreamUriMode.HandlerTls, SpikeHarness.ApiHost, apiHost),
            await CheckVerifyAsync(harness, "V1", "tls_verify=true, SNI api.example.test (in cert SAN)", api with { TlsVerify = true }, SpikeHarness.ClientHost, "200"),
            await CheckVerifyAsync(harness, "V2", "tls_verify=true, preserve_host SNI evil.example.test (not in SAN)", api with { TlsVerify = true, PreserveHost = true }, WrongHost, "502 AuthenticationException"),
            await CheckVerifyAsync(harness, "V3", "tls_verify=false, preserve_host SNI evil.example.test", api with { PreserveHost = true }, WrongHost, "200"),
        ];
    }

    private static async Task<ScenarioResult> CheckSniAsync(
        SpikeHarness harness,
        string id,
        string scenario,
        ServiceDefinition service,
        UpstreamUriMode mode,
        string expectedSni,
        string expectedHost,
        string clientHost = SpikeHarness.ClientHost)
    {
        var result = await harness.SendAsync(service, harness.Upstreams.Tls, "/echo", mode, clientHost);
        return ScenarioResult.Compare(
            id,
            Requirement,
            scenario,
            $"200 SNI={expectedSni} Host={expectedHost}",
            $"{result.StatusCode} SNI={result.Header(EchoHeaders.Sni)} Host={result.Header(EchoHeaders.Host)}");
    }

    private static async Task<ScenarioResult> CheckVerifyAsync(
        SpikeHarness harness,
        string id,
        string scenario,
        ServiceDefinition service,
        string clientHost,
        string expected)
    {
        var result = await harness.SendAsync(service, harness.Upstreams.Tls, "/echo", clientHost: clientHost);
        var failure = result.FindInChain<AuthenticationException>() is null ? string.Empty : $" {nameof(AuthenticationException)}";
        return ScenarioResult.Compare(id, Requirement, scenario, expected, $"{result.StatusCode}{failure}");
    }
}

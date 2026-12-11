using System.Security.Authentication;
using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Scenarios;

internal static class Http2TlsScenarios
{
    private const string TlsRequirement = "3";
    private const string PoolRequirement = "5";
    private const string WrongHost = "evil.example.test:8443";
    private const string Http2 = "HTTP/2";
    private const string Http11 = "HTTP/1.1";
    private const string Rejected = "502 - SNI=-";

    public static async Task<IReadOnlyList<ScenarioResult>> RunAsync(SpikeHarness harness)
    {
        var grpcs = new ServiceDefinition(ServiceProtocols.Grpcs, SpikeHarness.ApiHost, harness.Upstreams.Tls.Port);
        var verified = grpcs with { TlsVerify = true };
        var https = verified with { Protocol = ServiceProtocols.Https, PreserveHost = true };
        var api = $"SNI={SpikeHarness.ApiHost}";
        return
        [
            await CheckAsync(harness, "T6*", "negative control: grpcs with TLS in ConnectCallback (http:// URI → :scheme http)", grpcs, UpstreamUriMode.PoolKeyHost, $"{Rejected} {nameof(HttpProtocolException)}"),
            await CheckAsync(harness, "T7", "grpcs, handler-owned TLS, https://<pool-key-host> URI + Host header", grpcs, UpstreamUriMode.HandlerTlsPoolKeyHost, $"200 {Http2} {api}"),
            await CheckAsync(harness, "V4", "grpcs handler-owned TLS, tls_verify=true, SNI in SAN (PlaintextStreamFilter check)", verified, UpstreamUriMode.HandlerTlsPoolKeyHost, $"200 {Http2} {api}"),
            await CheckAsync(harness, "V5", "grpcs handler-owned TLS, tls_verify=true, preserve_host SNI evil.example.test", verified with { PreserveHost = true }, UpstreamUriMode.HandlerTlsPoolKeyHost, $"{Rejected} {nameof(AuthenticationException)}", WrongHost),
            await CheckAsync(harness, "V6", "https handler-owned TLS, tls_verify=true, preserve_host SNI evil.example.test", https, UpstreamUriMode.HandlerTlsPoolKeyHost, $"{Rejected} {nameof(AuthenticationException)}", WrongHost),
            await CheckAsync(harness, "V7", "https handler-owned TLS, tls_verify=false, preserve_host SNI evil.example.test", https with { TlsVerify = false }, UpstreamUriMode.HandlerTlsPoolKeyHost, $"200 {Http11} SNI=evil.example.test", WrongHost),
            await CheckVerifyProfilesSplitAsync(harness, grpcs, verified),
        ];
    }

    private static async Task<ScenarioResult> CheckAsync(
        SpikeHarness harness,
        string id,
        string scenario,
        ServiceDefinition service,
        UpstreamUriMode mode,
        string expected,
        string clientHost = SpikeHarness.ClientHost)
    {
        var result = await harness.SendAsync(service, harness.Upstreams.Tls, "/echo", mode, clientHost);
        return ScenarioResult.Compare(id, TlsRequirement, scenario, expected, Describe(result));
    }

    private static async Task<ScenarioResult> CheckVerifyProfilesSplitAsync(SpikeHarness harness, ServiceDefinition plain, ServiceDefinition verified)
    {
        var connections = new List<string>();
        foreach (var service in new[] { verified, plain, verified, plain })
        {
            var result = await harness.SendAsync(service, harness.Upstreams.Tls, "/echo", UpstreamUriMode.HandlerTlsPoolKeyHost);
            connections.Add(result.Header(EchoHeaders.Connection));
        }

        var shape = $"same={connections[0] == connections[2] && connections[1] == connections[3]} split={connections[0] != connections[1]}";
        return ScenarioResult.Compare("P5", PoolRequirement, "grpcs handler-owned TLS: same SNI, tls_verify on/off/on/off", "same=True split=True", shape);
    }

    private static string Describe(ForwardResult result)
    {
        var failure = result.FindInChain<AuthenticationException>() is not null
            ? $" {nameof(AuthenticationException)}"
            : result.FindInChain<HttpProtocolException>() is not null ? $" {nameof(HttpProtocolException)}" : string.Empty;
        return $"{result.StatusCode} {result.Header(EchoHeaders.Protocol)} SNI={result.Header(EchoHeaders.Sni)}{failure}";
    }
}

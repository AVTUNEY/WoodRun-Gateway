using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Harness;
using WoodRun.Spikes.ConnectOverride.Scenarios;
using WoodRun.Spikes.ConnectOverride.Upstream;
using Yarp.ReverseProxy.Forwarder;

using var certificate = TestCertificate.Create([SpikeHarness.ApiHost, SpikeHarness.OtherHost]);
await using var upstreams = await EchoUpstreams.StartAsync(certificate);
var forwarderHostBuilder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
forwarderHostBuilder.Services.AddHttpForwarder();
using var forwarderHost = forwarderHostBuilder.Build();
var evidence = new TlsHandshakeEvidence();
using var handler = SharedHandlerFactory.Create(new UpstreamConnector(certificate), evidence, new UpstreamTlsPolicyFilter(evidence, certificate));
using var invoker = new HttpMessageInvoker(handler);
var harness = new SpikeHarness(new ForwardingClient(forwarderHost.Services.GetRequiredService<IHttpForwarder>(), invoker), upstreams);

List<ScenarioResult> results =
[
    .. await RoutingScenarios.RunAsync(harness),
    .. await HostHeaderScenarios.RunAsync(harness),
    .. await TlsScenarios.RunAsync(harness),
    .. await Http2TlsScenarios.RunAsync(harness),
    .. await TimeoutScenarios.RunAsync(harness),
    .. await PoolingScenarios.RunAsync(harness),
];

Console.WriteLine($"Environment: {System.Runtime.InteropServices.RuntimeInformation.OSDescription} {System.Runtime.InteropServices.RuntimeInformation.OSArchitecture}, .NET {Environment.Version}");
ResultTable.Print(results, Console.Out);
return results.TrueForAll(static result => result.Passed) ? 0 : 1;

using System.Net;
using WoodRun.Spikes.ConnectOverride.Echo;
using WoodRun.Spikes.ConnectOverride.Upstream;

namespace WoodRun.Spikes.ConnectOverride.Harness;

internal sealed class SpikeHarness(ForwardingClient client, EchoUpstreams upstreams)
{
    public const string ApiHost = "api.example.test";
    public const string OtherHost = "other.example.test";
    public const string ClientHost = "client.example.test:9000";

    public EchoUpstreams Upstreams => upstreams;

    public Task<ForwardResult> SendAsync(
        ServiceDefinition service,
        IPEndPoint target,
        string path,
        UpstreamUriMode mode = UpstreamUriMode.PoolKeyHost,
        string clientHost = ClientHost,
        long bodyLength = 0)
    {
        var plan = UpstreamPlanBuilder.Build(service, target, clientHost, mode);
        return client.SendAsync(plan, new ForwardRequest(path, clientHost, bodyLength));
    }
}

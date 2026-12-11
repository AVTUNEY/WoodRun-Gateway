using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Spikes.ConnectOverride.Upstream;

internal sealed class UpstreamRequestTransformer(UpstreamPlan plan) : HttpTransformer
{
    public override async ValueTask TransformRequestAsync(
        HttpContext httpContext,
        HttpRequestMessage proxyRequest,
        string destinationPrefix,
        CancellationToken cancellationToken)
    {
        await base.TransformRequestAsync(httpContext, proxyRequest, destinationPrefix, cancellationToken);
        proxyRequest.Headers.Host = plan.HostHeader;
        proxyRequest.Options.Set(UpstreamPlan.OptionKey, plan);
    }
}

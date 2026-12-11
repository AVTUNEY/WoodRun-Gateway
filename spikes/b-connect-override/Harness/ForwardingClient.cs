using WoodRun.Spikes.ConnectOverride.Upstream;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Spikes.ConnectOverride.Harness;

internal sealed class ForwardingClient(IHttpForwarder forwarder, HttpMessageInvoker invoker)
{
    public async Task<ForwardResult> SendAsync(UpstreamPlan plan, ForwardRequest request)
    {
        var context = CreateContext(request);
        var config = new ForwarderRequestConfig
        {
            ActivityTimeout = plan.ReadTimeout,
            Version = plan.HttpVersion,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        var started = TimeProvider.System.GetTimestamp();
        var error = await forwarder.SendAsync(context, plan.DestinationPrefix, invoker, config, new UpstreamRequestTransformer(plan));
        var elapsed = TimeProvider.System.GetElapsedTime(started);
        var exception = context.Features.Get<IForwarderErrorFeature>()?.Exception;
        return new ForwardResult(context.Response.StatusCode, error, exception, elapsed, context.Response.Headers);
    }

    private static DefaultHttpContext CreateContext(ForwardRequest request)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = request.BodyLength > 0 ? HttpMethods.Post : HttpMethods.Get;
        context.Request.Scheme = Uri.UriSchemeHttp;
        context.Request.Host = new HostString(request.ClientHost);
        context.Request.Path = request.Path;
        if (request.BodyLength > 0)
        {
            context.Request.Body = new GeneratedBodyStream(request.BodyLength);
            context.Request.ContentLength = request.BodyLength;
        }

        context.Response.Body = new MemoryStream();
        return context;
    }
}

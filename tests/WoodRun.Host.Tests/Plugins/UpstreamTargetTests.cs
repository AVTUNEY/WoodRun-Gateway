using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using WoodRun.Host.Hosting;

namespace WoodRun.Host.Tests.Plugins;

public sealed class UpstreamTargetTests
{
    private const string Body = "targeted upstream";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(false, "no")]
    [InlineData(true, "no")]
    [InlineData(false, "yes")]
    public async Task Plugins_retarget_the_upstream(bool tls, string buffer)
    {
        await using var upstream = await TestUpstream.StartAsync(HttpProtocols.Http1, tls, static app => app.Run(ReplyAsync));
        var scheme = tls ? "https" : "http";
        var config = $$$$"""
            {"_format_version":"3.0",
             "services":[{"name":"unused","url":"http://127.0.0.1:9/","routes":[{"name":"r","paths":["/"],
               "plugins":[{"name":"test-target","config":{"scheme":"{{{{scheme}}}}","port":"{{{{upstream.Port}}}}","buffer":"{{{{buffer}}}}"}}]}]}]}
            """;
        await using var gateway = await TestGateway.StartAsync(config, plugins: new GatewayPlugins([new TargetPluginDefinition()]), loadedPlugins: "bundled,test-target");

        using var response = await gateway.Proxy.GetAsync("/anything", Cancellation);

        Assert.Equal(Body + " /targeted " + scheme, await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal("200", response.Headers.GetValues("X-Upstream-Status").Single());
        Assert.Equal("text/plain", response.Headers.GetValues("X-Upstream-Type").Single());
        var expectedLength = buffer == "yes" ? (Body + " /targeted " + scheme).Length.ToString(System.Globalization.CultureInfo.InvariantCulture) : "none";
        Assert.Equal(expectedLength, response.Headers.GetValues("X-Buffered-Length").Single());
    }

    private static Task ReplyAsync(HttpContext context)
    {
        context.Response.ContentType = "text/plain";
        return context.Response.WriteAsync(string.Concat(Body, " ", context.Request.Path.Value, " ", context.Request.Scheme), context.RequestAborted);
    }
}

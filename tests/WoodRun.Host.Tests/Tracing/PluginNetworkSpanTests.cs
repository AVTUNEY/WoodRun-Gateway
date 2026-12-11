using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Tracing.Instrumentation;

namespace WoodRun.Host.Tests.Tracing;

public sealed class PluginNetworkSpanTests
{
    [Fact]
    public async Task Outbound_HTTP_span_records_the_request_and_response_under_the_plugin()
    {
        await using var endpoint = await TestUpstream.StartAsync(HttpProtocols.Http1, false, static app => app.Run(static http => http.Response.WriteAsync("ok")));
        using var options = TraceOptions.Create(["http_client", "plugin_access"], 1, ["probe"])!;
        var spans = new RequestSpans(options, new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "test", null));
        using var client = new HttpMessageInvoker(new SocketsHttpHandler());
        var address = $"http://127.0.0.1:{endpoint.Port}/test?filter=value";
        using (spans.Plugin("access", "probe"))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, address);
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            response.EnsureSuccessStatusCode();
        }

        var http = Assert.Single(spans.Completed, span => span.Name == "woodrun.internal.request");
        var plugin = Assert.Single(spans.Completed, span => span.Name == "woodrun.access.plugin.probe");
        Assert.Equal(plugin.Id, http.ParentId);
        Assert.Contains(http.Attributes, tag => tag.Key == "http.url" && tag.Text == $"http://127.0.0.1:{endpoint.Port}/test?*");
        Assert.Contains(http.Attributes, tag => tag.Key == "http.method" && tag.Text == "GET");
        Assert.Contains(http.Attributes, tag => tag.Key == "http.status_code" && tag.Number == 200);
    }
}

using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Tests.Requests;

public sealed class ServiceTargetTests
{
    [Fact]
    public void Set_target_overrides_the_upstream_and_its_host_header()
    {
        var context = Context();

        context.ServiceRequest.SetTarget("api.example.test", 8443);

        Assert.Equal("api.example.test", context.Overrides.TargetHost);
        Assert.Equal(8443, context.Overrides.TargetPort);
        Assert.Equal("api.example.test", context.Overrides.Host);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Set_target_rejects_invalid_ports(int port) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Context().ServiceRequest.SetTarget("api.example.test", port));

    [Fact]
    public void Enable_buffering_marks_buffered_proxying()
    {
        var context = Context();

        context.ServiceRequest.EnableBuffering();

        Assert.True(context.IsBufferedProxying);
    }

    [Fact]
    public void Service_response_reads_the_upstream_status_headers_and_buffered_body()
    {
        var context = Context();
        Assert.Null(context.ServiceResponse.Status);
        Assert.Null(context.ServiceResponse.GetHeader("Content-Type"));

        using var upstream = new HttpResponseMessage(HttpStatusCode.Created) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        upstream.Headers.TryAddWithoutValidation("X-Upstream", "yes");
        context.UpstreamResponse = upstream;
        context.BufferedBody = "{}"u8.ToArray();

        Assert.Equal(201, context.ServiceResponse.Status);
        Assert.Equal("yes", context.ServiceResponse.GetHeader("X-Upstream"));
        Assert.Equal("application/json; charset=utf-8", context.ServiceResponse.GetHeader("Content-Type"));
        Assert.Equal("{}"u8.ToArray(), context.ServiceResponse.GetRawBody());
    }

    private static PluginContext Context() => new(new DefaultHttpContext(), ConfigSnapshot.Empty, "request", null);
}

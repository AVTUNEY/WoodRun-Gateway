using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests;

public sealed class ProxyListenerTests
{
    [Fact]
    public async Task Proxy_answers_unknown_paths_with_the_no_route_error()
    {
        await using var gateway = await TestGateway.StartAsync();

        using var response = await gateway.Proxy.GetAsync("/nowhere", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("no Route matched with those values", body!["message"]!.GetValue<string>());
        Assert.Equal("woodrun/" + WoodRun.Core.ProductVersion.Current, response.Headers.Server.ToString());
    }

    [Fact]
    public async Task Proxy_uses_routes_from_a_config_posted_later()
    {
        await using var gateway = await TestGateway.StartAsync();
        var config = """{"_format_version":"3.0","routes":[{"name":"orphan","paths":["/orphan"]}]}""";

        using var post = await gateway.Admin.PostAsJsonAsync("/config", new { config }, TestContext.Current.CancellationToken);
        using var response = await gateway.Proxy.GetAsync("/orphan", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}

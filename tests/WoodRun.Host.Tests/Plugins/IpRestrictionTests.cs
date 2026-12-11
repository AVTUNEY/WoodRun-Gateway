using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests.Plugins;

public sealed class IpRestrictionTests
{
    [Fact(DisplayName = "blocks a request when the IP is denied")]
    public async Task Default_message_names_the_client_address()
    {
        await using var gateway = await TestGateway.StartAsync("""
            {"_format_version":"3.0","routes":[{"name":"r","paths":["/"],"plugins":[{"name":"ip-restriction","config":{"deny":["127.0.0.0/8"]}}]}]}
            """);

        using var response = await gateway.Proxy.GetAsync("/", TestContext.Current.CancellationToken);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("IP address not allowed: 127.0.0.1", body["message"]!.GetValue<string>());
    }
}

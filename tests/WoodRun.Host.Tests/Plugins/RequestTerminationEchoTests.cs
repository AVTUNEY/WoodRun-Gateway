using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests.Plugins;

public sealed class RequestTerminationEchoTests
{
    private const string Config = """
        {"_format_version":"3.0",
         "services":[{"name":"svc","url":"http://127.0.0.1:1","routes":[{"name":"echo","paths":["~/echo/(?<id>\\d+)"],"plugins":[
            {"name":"request-termination","config":{"status_code":418,"echo":true,"trigger":"x-debug"}}]}]}]}
        """;

    [Fact(DisplayName = "echos a request if the trigger is specified as a header")]
    public async Task Echoes_the_request_when_triggered()
    {
        await using var gateway = await TestGateway.StartAsync(Config);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/echo/42?flag&a=1&a=2")
        {
            Headers = { { "X-Debug", "on" } },
            Content = new StringContent("""{"hello":"world"}""", Encoding.UTF8, "application/json"),
        };

        using var response = await gateway.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
        var echo = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;

        Assert.Equal((HttpStatusCode)418, response.StatusCode);
        Assert.Null(echo["message"]);
        Assert.Equal("POST", echo["request"]!["method"]!.GetValue<string>());
        Assert.Equal("/echo/42", echo["request"]!["path"]!.GetValue<string>());
        Assert.True(echo["request"]!["query"]!["flag"]!.GetValue<bool>());
        Assert.Equal("""["1","2"]""", echo["request"]!["query"]!["a"]!.ToJsonString());
        Assert.Equal("on", echo["request"]!["headers"]!["x-debug"]!.GetValue<string>());
        Assert.Equal("world", echo["request"]!["body"]!["hello"]!.GetValue<string>());
        Assert.Equal("""{"hello":"world"}""", echo["request"]!["raw_body"]!.GetValue<string>());
        Assert.Equal("42", echo["request"]!["uri_captures"]!["named"]!["id"]!.GetValue<string>());
        Assert.Equal("echo", echo["matched_route"]!["name"]!.GetValue<string>());
        Assert.Equal("svc", echo["matched_service"]!["name"]!.GetValue<string>());
        Assert.NotNull(echo["gateway"]!["worker_pid"]);
    }

    [Fact(DisplayName = "doesn't echo a request if the trigger is set but not specified")]
    public async Task Proxies_when_not_triggered()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var response = await gateway.Proxy.GetAsync("/echo/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }
}

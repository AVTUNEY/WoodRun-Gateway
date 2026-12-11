using System.Net;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests.Plugins;

public sealed class PluginRuntimeTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Access_handlers_run_in_priority_order_and_reach_the_upstream()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """
            {"name":"second","config":{"tag":"s"}},
            {"name":"first","config":{"tag":"f"}}
            """));

        using var response = await bed.Proxy.GetAsync("/echo", Cancellation);
        var echo = JsonNode.Parse(await response.Content.ReadAsStringAsync(Cancellation))!;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("f", echo["headers"]!["x-seen-first"]!.GetValue<string>());
        Assert.Equal("s", echo["headers"]!["x-seen-second"]!.GetValue<string>());
        Assert.Equal("f", response.Headers.GetValues("X-Filter-first").Single());
        Assert.Equal(["access:first:f", "access:second:s", "header_filter:first:f", "header_filter:second:s", "log:first:service:200", "log:second:service:200"], await JournalAsync(bed, 6));
    }

    [Fact]
    public async Task A_route_config_wins_over_the_global_config()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """
            {"name":"first","config":{"tag":"global"}},
            {"name":"first","route":"echo","config":{"tag":"route"}}
            """));

        using var response = await bed.Proxy.GetAsync("/echo", Cancellation);

        Assert.Equal("route", response.Headers.GetValues("X-Filter-first").Single());
    }

    [Fact]
    public async Task An_exit_skips_later_access_handlers_but_keeps_their_header_filters()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """
            {"name":"test-exit","config":{"mode":"json"}},
            {"name":"second","config":{"tag":"s"}}
            """));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo") { Headers = { { "X-Exit", "1" } } };

        using var response = await bed.Proxy.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("""{"message":"go/away"}""", await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal("application/json; charset=utf-8", response.Content.Headers.ContentType!.ToString());
        Assert.Equal("test", response.Headers.GetValues("X-Exit-Reason").Single());
        Assert.Equal("s", response.Headers.GetValues("X-Filter-second").Single());
        Assert.Equal(["header_filter:second:s", "log:second:exit:403"], await JournalAsync(bed, 2));
    }

    [Fact]
    public async Task An_error_exit_uses_the_error_template()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """{"name":"test-exit","config":{"mode":"error"}}"""));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo") { Headers = { { "X-Exit", "1" } } };

        using var response = await bed.Proxy.SendAsync(request, Cancellation);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(Cancellation))!;

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Unauthorized", body["message"]!.GetValue<string>());
        Assert.Equal("Key", response.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task A_failing_access_handler_answers_500()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """{"name":"test-exit","config":{"mode":"throw"}}"""));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo") { Headers = { { "X-Exit", "1" } } };

        using var response = await bed.Proxy.SendAsync(request, Cancellation);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(Cancellation))!;

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("An unexpected error occurred", body["message"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_rewrite_exit_ends_the_request_before_routing()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """{"name":"test-exit"}"""));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/nowhere") { Headers = { { "X-Rewrite-Exit", "1" } } };

        using var response = await bed.Proxy.SendAsync(request, Cancellation);

        Assert.Equal((HttpStatusCode)418, response.StatusCode);
        Assert.Equal("short and stout", await response.Content.ReadAsStringAsync(Cancellation));
    }

    [Fact]
    public async Task Global_plugins_filter_gateway_errors_without_a_route()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """{"name":"first","config":{"tag":"g"}}"""));

        using var response = await bed.Proxy.GetAsync("/nowhere", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("g", response.Headers.GetValues("X-Filter-first").Single());
        Assert.Equal(["header_filter:first:g", "log:first:exit:404"], await JournalAsync(bed, 2));
    }

    [Fact]
    public async Task A_consumer_config_applies_once_the_consumer_is_known()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """
            {"name":"test-auth"},
            {"name":"first","config":{"tag":"anyone"}},
            {"name":"first","consumer":"alice","config":{"tag":"alice"}}
            """, ""","consumers":[{"username":"alice"}]"""));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo") { Headers = { { "X-Consumer", "alice" } } };

        using var anonymous = await bed.Proxy.GetAsync("/echo", Cancellation);
        using var alice = await bed.Proxy.SendAsync(request, Cancellation);

        Assert.Equal("anyone", anonymous.Headers.GetValues("X-Filter-first").Single());
        Assert.Equal("alice", alice.Headers.GetValues("X-Filter-first").Single());
    }

    [Fact]
    public async Task Body_filters_rewrite_proxied_and_exit_bodies()
    {
        await using var bed = await PluginTestBed.StartAsync(port => Config(port, """
            {"name":"test-upper"},
            {"name":"test-exit"}
            """));
        using var request = new HttpRequestMessage(HttpMethod.Get, "/echo") { Headers = { { "X-Exit", "1" } } };

        using var proxied = await bed.Proxy.GetAsync("/echo", Cancellation);
        using var exited = await bed.Proxy.SendAsync(request, Cancellation);

        Assert.StartsWith("{\"PATH\":\"/\",\"HEADERS\":", await proxied.Content.ReadAsStringAsync(Cancellation), StringComparison.Ordinal);
        Assert.Equal("BYE", await exited.Content.ReadAsStringAsync(Cancellation));
    }

    private static string Config(int port, string plugins, string extra = "") => $$"""
        {"_format_version":"3.0",
         "services":[{"name":"echo","url":"http://127.0.0.1:{{port}}","routes":[{"name":"echo","paths":["/echo"]}]}],
         "plugins":[{{plugins}}]{{extra}}}
        """;

    private static async Task<IReadOnlyList<string>> JournalAsync(PluginTestBed bed, int expected)
    {
        for (var attempt = 0; attempt < 50 && bed.Journal.Entries.Count < expected; attempt++)
        {
            await Task.Delay(20, Cancellation);
        }

        return bed.Journal.Entries;
    }
}

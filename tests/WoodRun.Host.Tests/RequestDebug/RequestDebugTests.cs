using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Configuration;
using WoodRun.Host.Tests.Plugins;

namespace WoodRun.Host.Tests.RequestDebug;

public sealed class RequestDebugTests
{
    private const string Filter = "X-WoodRun-Request-Debug";
    private const string Token = "X-WoodRun-Request-Debug-Token";
    private const string Output = "X-WoodRun-Request-Debug-Output";
    private const string FileName = ".request_debug_token";
    private const string ConfiguredToken = "request-debug-fixture";
    private const string PluginId = "272fdfb3-3fa0-4db3-aac4-6879243c81b5";

    [Fact]
    public async Task Default_token_rotates_and_is_private()
    {
        var prefix = Directory.CreateTempSubdirectory("woodrun-debug-token-");
        var path = Path.Combine(prefix.FullName, FileName);
        var settings = new Dictionary<string, ConfigurationValue> { ["prefix"] = prefix.FullName };
        try
        {
            var firstToken = await ReadAfterStartupAsync(settings, path);
            Assert.True(Guid.TryParseExact(firstToken, "D", out _));

            await using var second = await TestGateway.StartAsync(settings: settings);
            Assert.NotEqual(firstToken, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
            if (!OperatingSystem.IsWindows())
            {
                Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
            }
        }
        finally
        {
            prefix.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Disabled_gateway_skips_token_and_response_header()
    {
        await using var gateway = await TestGateway.StartAsync(settings: new Dictionary<string, ConfigurationValue> { ["request_debug"] = "off" });
        Assert.False(File.Exists(Path.Combine(gateway.Prefix, FileName)));
        using var response = await SendAsync(gateway, "*");
        Assert.False(response.Headers.Contains(Output));
    }

    [Theory]
    [InlineData(null, null, null, false)]
    [InlineData("invalid", null, null, false)]
    [InlineData("*", "127.0.0.2", null, true)]
    [InlineData("*", "::1", null, true)]
    [InlineData("*", "192.0.2.10", null, false)]
    [InlineData("*", "192.0.2.10", "incorrect", false)]
    [InlineData("*", "192.0.2.10", ConfiguredToken, true)]
    public async Task Authorizes_using_the_effective_client_address(string? filter, string? address, string? token, bool expected)
    {
        await using var gateway = await TestGateway.StartAsync(settings: new Dictionary<string, ConfigurationValue>
        {
            ["request_debug_token"] = ConfiguredToken,
            ["trusted_ips"] = "127.0.0.1/32",
        });
        Assert.Equal(ConfiguredToken, await File.ReadAllTextAsync(Path.Combine(gateway.Prefix, FileName), TestContext.Current.CancellationToken));
        using var response = await SendAsync(gateway, filter, address, token);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(expected, response.Headers.Contains(Output));
        if (expected)
        {
            var timing = JsonNode.Parse(Assert.Single(response.Headers.GetValues(Output)))!;
            Assert.Equal(Assert.Single(response.Headers.GetValues("X-WoodRun-Request-Id")), timing["request_id"]!.GetValue<string>());
            Assert.NotNull(timing["child"]!["access"]!["child"]!["router"]!["total_time"]);
            Assert.Null(timing["workspace_id"]);
        }
    }

    [Fact]
    public async Task Access_exit_records_the_plugin_instance_and_workspace()
    {
        await using var bed = await PluginTestBed.StartBundledAsync(port => $$"""
            {"_format_version":"3.0","services":[{"name":"s","url":"http://127.0.0.1:{{port}}","routes":[{"name":"r","paths":["/"]}]}],
             "plugins":[{"id":"{{PluginId}}","name":"key-auth"}]}
            """);
        using var response = await SendAsync(bed.Gateway, "*");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var timing = JsonNode.Parse(Assert.Single(response.Headers.GetValues(Output)))!;
        Assert.True(Guid.TryParse(timing["workspace_id"]!.GetValue<string>(), out _));
        var child = timing["child"]!;
        Assert.NotNull(child["access"]!["child"]!["plugins"]!["child"]!["key-auth"]!["child"]![PluginId]!["total_time"]);
        Assert.NotNull(child["header_filter"]);
        Assert.Null(child["upstream"]);
    }

    [Fact]
    public async Task Proxied_request_measures_phases_and_removes_control_headers()
    {
        await using var bed = await PluginTestBed.StartBundledAsync(port => $$"""
            {"_format_version":"3.0","services":[{"name":"s","url":"http://localhost:{{port}}","routes":[{"name":"r","paths":["/"]}]}]}
            """);
        using var response = await SendAsync(bed.Gateway, "*", token: ConfiguredToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var upstream = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!["headers"]!.AsObject();
        Assert.DoesNotContain(upstream, pair => pair.Key.StartsWith(Filter, StringComparison.OrdinalIgnoreCase));
        var timing = JsonNode.Parse(Assert.Single(response.Headers.GetValues(Output)))!;
        var child = timing["child"]!;
        foreach (var phase in new[] { "rewrite", "access", "header_filter", "balancer" })
        {
            Assert.True(child[phase]!["total_time"]!.GetValue<double>() >= 0);
        }

        Assert.Null(child["access"]!["child"]!["plugins"]);
        Assert.NotNull(child["access"]!["child"]!["dns"]!["child"]!["localhost"]!["child"]!["resolve"]!["cache_hit"]);
        Assert.Equal(child["upstream"]!["total_time"]!.GetValue<int>(), child["upstream"]!["child"]!["time_to_first_byte"]!["total_time"]!.GetValue<int>());
        Assert.Null(child["upstream"]!["child"]!["streaming"]);
    }

    private static async Task<string> ReadAfterStartupAsync(IReadOnlyDictionary<string, ConfigurationValue> settings, string path)
    {
        await using var gateway = await TestGateway.StartAsync(settings: settings);
        return await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
    }

    private static async Task<HttpResponseMessage> SendAsync(TestGateway gateway, string? filter, string? address = null, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        foreach (var (name, value) in new[] { (Filter, filter), (Token, token), ("X-Real-IP", address) })
        {
            if (value is not null)
            {
                request.Headers.Add(name, value);
            }
        }

        return await gateway.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
    }
}

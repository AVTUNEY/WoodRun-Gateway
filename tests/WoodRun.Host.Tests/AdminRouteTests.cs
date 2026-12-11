using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests;

public sealed class AdminRouteTests
{
    private const string Config = """
        {"_format_version":"3.0","services":[{"name":"echo","host":"echo.test","routes":[{"name":"r1","paths":["/e"]}]}],
         "upstreams":[{"name":"pool","targets":[{"target":"a.test:8000"}]}]}
        """;

    [Fact]
    public async Task Enabled_plugins_lists_the_loaded_plugins()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        var body = await gateway.Admin.GetFromJsonAsync<JsonObject>("/plugins/enabled", Token);

        var names = body!["enabled_plugins"]!.AsArray().Select(static name => name!.GetValue<string>()).ToList();
        Assert.Contains("key-auth", names);
        Assert.Contains("cors", names);
    }

    [Theory]
    [InlineData("/targets")]
    [InlineData("/targets/00000000-0000-4000-8000-000000000001")]
    [InlineData("/targets/00000000-0000-4000-8000-000000000001/upstream")]
    [InlineData("/snis/a.test/certificate")]
    public async Task Disabled_endpoints_answer_not_found(string path)
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var response = await gateway.Admin.GetAsync(path, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Nested_write_without_a_database_checks_the_parent_first()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var missing = await gateway.Admin.PostAsJsonAsync("/services/missing/routes", _route, Token);
        using var existing = await gateway.Admin.PostAsJsonAsync("/services/echo/routes", _route, Token);

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, existing.StatusCode);
    }

    [Fact]
    public async Task Targets_are_addressed_by_formatted_address()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var formatted = await gateway.Admin.GetAsync("/upstreams/pool/targets/a.test:8000", Token);
        using var unformatted = await gateway.Admin.GetAsync("/upstreams/pool/targets/a.test", Token);

        Assert.Equal(HttpStatusCode.OK, formatted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unformatted.StatusCode);
    }

    [Fact]
    public async Task Certificates_are_looked_up_by_sni_name()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var unknown = await gateway.Admin.GetAsync("/certificates/unknown.test", Token);
        var body = await unknown.Content.ReadFromJsonAsync<JsonObject>(Token);

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal("SNI not found", body!["message"]!.GetValue<string>());
    }

    [Fact]
    public async Task Endpoints_are_listed_segment_by_segment()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        var body = await gateway.Admin.GetFromJsonAsync<JsonObject>("/endpoints", Token);

        var paths = body!["data"]!.AsArray().Select(static path => path!.GetValue<string>()).ToList();
        Assert.Equal("/", paths[0]);
        Assert.Contains("/consumers/{consumers}/key-auth/{keyauth_credentials}", paths);
        Assert.Contains("/routes/{routes}/service", paths);
        Assert.True(paths.IndexOf("/acls/{acls}/consumer") < paths.IndexOf("/basic-auths"));
        Assert.Equal(paths.OrderBy(static path => path.Replace('/', '\0'), StringComparer.Ordinal), paths);
    }

    [Fact]
    public async Task Schemas_are_served_and_validated()
    {
        await using var gateway = await TestGateway.StartAsync(Config);

        using var plugin = await gateway.Admin.GetAsync("/schemas/plugins/key-auth", Token);
        using var missing = await gateway.Admin.GetAsync("/schemas/plugins/no-such-plugin", Token);
        using var valid = await gateway.Admin.PostAsJsonAsync("/schemas/services/validate", new { host = "a.test" }, Token);
        using var invalid = await gateway.Admin.PostAsJsonAsync("/schemas/services/validate", new { port = 1 }, Token);

        Assert.Equal(HttpStatusCode.OK, plugin.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("schema validation successful", (await valid.Content.ReadFromJsonAsync<JsonObject>(Token))!["message"]!.GetValue<string>());
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    private static readonly object _route = new { paths = new[] { "/x" } };

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}

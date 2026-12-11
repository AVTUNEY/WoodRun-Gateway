using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Tests;

public sealed class GatewayHostTests
{
    private const string EchoConfig = """
        {"_format_version":"3.0","services":[{"name":"echo","host":"echo.test","routes":[{"name":"r1","paths":["/e"]}]}]}
        """;

    [Fact]
    public async Task Admin_ServesEntitiesFromDeclarativeConfig()
    {
        await using var gateway = await TestGateway.StartAsync(EchoConfig);

        var service = await gateway.Admin.GetFromJsonAsync<JsonObject>("/services/echo", TestContext.Current.CancellationToken);
        var routes = await gateway.Admin.GetFromJsonAsync<JsonObject>("/services/echo/routes", TestContext.Current.CancellationToken);

        Assert.Equal("echo.test", service!["host"]!.GetValue<string>());
        Assert.Equal("r1", routes!["data"]![0]!["name"]!.GetValue<string>());
    }

    [Fact]
    public async Task Admin_SetsProductHeaders()
    {
        await using var gateway = await TestGateway.StartAsync();

        using var response = await gateway.Admin.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Equal("woodrun/" + WoodRun.Core.ProductVersion.Current, response.Headers.Server.ToString());
        Assert.True(response.Headers.Contains("X-WoodRun-Admin-Request-ID"));
        Assert.True(response.Headers.Contains("X-WoodRun-Admin-Latency"));
    }

    [Fact]
    public async Task Admin_RejectsWritesWithoutDatabase()
    {
        await using var gateway = await TestGateway.StartAsync(EchoConfig);

        using var response = await gateway.Admin.PostAsJsonAsync("/services", new { name = "x", host = "x.test" }, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<JsonObject>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal("cannot create 'services' entities when not using a database", body!["message"]!.GetValue<string>());
    }

    [Fact]
    public async Task Admin_DeleteOfMissingEntity_ReturnsNoContent()
    {
        await using var gateway = await TestGateway.StartAsync(EchoConfig);

        using var response = await gateway.Admin.DeleteAsync("/services/missing", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Status_IsNotReadyUntilConfigured()
    {
        await using var gateway = await TestGateway.StartAsync();

        using var before = await gateway.Status.GetAsync("/status/ready", TestContext.Current.CancellationToken);
        using var post = await gateway.Admin.PostAsJsonAsync("/config", new { config = EchoConfig }, TestContext.Current.CancellationToken);
        using var after = await gateway.Status.GetAsync("/status/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, before.StatusCode);
        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task Status_CountsConnectionsAndRequests()
    {
        await using var gateway = await TestGateway.StartAsync();

        var status = await gateway.Status.GetFromJsonAsync<JsonObject>("/status", TestContext.Current.CancellationToken);

        Assert.True(status!["server"]!["connections_accepted"]!.GetValue<long>() >= 1);
        Assert.True(status["server"]!["total_requests"]!.GetValue<long>() >= 1);
    }
}

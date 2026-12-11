using System.Net;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AzureFunctions;

public sealed class AzureFunctionsAccessTests(AzureFunctionsAccessFixture fixture) : IClassFixture<AzureFunctionsAccessFixture>
{
    private const string Host = "azure2.test";

    [Fact(DisplayName = "Plugin: Azure Functions (access) passes request query parameters")]
    public async Task Passes_query_parameters()
    {
        var response = await ServerlessRequests.GetAsync(fixture.Proxy, Host, "/?hello=world");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("""{"hello":"world"}""", response.Json["query_args"]!.ToJsonString());
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) passes request body")]
    public async Task Passes_body()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Get, Host, "/?hello=world", "I'll be back");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("I'll be back", response.Json["body"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) passes the path parameters")]
    public async Task Passes_path()
    {
        var response = await ServerlessRequests.GetAsync(fixture.Proxy, Host, "/and/then/some");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Contains("/request/test-func-name", response.Json["uri"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) passes the method")]
    public async Task Passes_method()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Post, Host, "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("POST", response.Json["method"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) passes the headers")]
    public async Task Passes_headers()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Get, Host, "/and/then/some", headers: ("Just-A-Header", "just a value"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("just a value", response.Json["headers"]!["just-a-header"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) injects the apikey and clientid")]
    public async Task Injects_apikey_and_clientid()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Post, Host, "/");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("anything_but_an_API_key", response.Json["headers"]!["x-functions-key"]!.GetValue<string>());
        Assert.Equal("and_no_clientid", response.Json["headers"]!["x-functions-clientid"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) returns server tokens with Via header")]
    public async Task Returns_via() =>
        Assert.Equal("2 woodrun/" + WoodRun.Core.ProductVersion.Current, (await ServerlessRequests.GetAsync(fixture.Proxy, Host, "/?hello=world")).Header("Via"));

    [Fact(DisplayName = "Plugin: Azure Functions (access) returns Content-Length header")]
    public async Task Returns_content_length() =>
        Assert.True((await ServerlessRequests.GetAsync(fixture.Proxy, Host, "/?hello=world")).ContentLength > 100);

    [Fact(DisplayName = "Plugin: Azure Functions (access) service upstream uri and request uri can not influence azure function")]
    public async Task Ignores_service_path()
    {
        var response = await ServerlessRequests.GetAsync(fixture.Proxy, "azure3.test", "/?hello=world");

        Assert.True(response.ContentLength > 100);
        Assert.StartsWith("/request/test-func-name?", response.Json["uri"]!.GetValue<string>(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) drops a client x-functions-key header when no apikey is configured")]
    public async Task Drops_client_function_key()
    {
        var response = await ServerlessRequests.SendAsync(fixture.Proxy, HttpMethod.Get, "azure-nokey.test", "/", headers: ("x-functions-key", "from-client"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.Json["headers"]!["x-functions-key"]);
    }

    [Fact(DisplayName = "Plugin: Azure Functions (access) answers 500 when the function host can not be reached")]
    public async Task Fails_when_unreachable()
    {
        var response = await ServerlessRequests.GetAsync(fixture.Proxy, "azure-unknown.test", "/");

        Assert.Equal(HttpStatusCode.InternalServerError, response.Status);
        Assert.Equal("An unexpected error occurred", response.Json["message"]!.GetValue<string>());
        Assert.Equal("application/json; charset=utf-8", response.Header("Content-Type"));
    }
}

using System.Globalization;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewayPayloadTests(GrpcGatewayFixture fixture) : IClassFixture<GrpcGatewayFixture>
{
    private HttpClient Client => fixture.Proxy.Http;

    [Fact(DisplayName = "gRPC-Gateway [#off] known types transformations Timestamp")]
    public async Task Timestamp()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var now8601 = now.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        var ago8601 = now.AddSeconds(-315).ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

        var response = await GrpcRequests.PostJsonAsync(Client, "/bounce", $$"""{"message":"hi","when":"{{ago8601}}","now":"{{now8601}}"}""");

        Assert.Equal(200, response.Status);
        GrpcGatewayProxyTests.AssertJson($$"""{"now":"{{now8601}}","reply":"hello hi","time_message":"{{ago8601}} was 5m15s ago"}""", response.Json);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] null in json")]
    public async Task Null_in_json()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/bounce", """{"message":null}""");

        Assert.Equal(400, response.Status);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] invalid json")]
    public async Task Invalid_json()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/bounce", """{"message":"invalid}""");

        Assert.Equal(400, response.Status);
        Assert.Equal("decode json err: Expected value but found unexpected end of string at character 21", response.Text);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] field type mismatch")]
    public async Task Field_type_mismatch()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/bounce", """{"message":1}""");

        Assert.Equal(400, response.Status);
        Assert.Equal("failed to encode payload", response.Text);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] regression empty array in json #10801")]
    public async Task Empty_array_in_json()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/v1/echo", """{"array":[],"nullable":"ahaha"}""");

        Assert.Equal(200, response.Status);
        GrpcGatewayProxyTests.AssertJson("""{"array":[],"nullable":"ahaha"}""", response.Json);
        Assert.Contains("[]", response.Text, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] regression empty message #10802")]
    public async Task Empty_message()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/v1/echo", """{"array":[],"nullable":""}""");

        Assert.Equal(200, response.Status);
        GrpcGatewayProxyTests.AssertJson("""{"array":[],"nullable":""}""", response.Json);
        Assert.Contains("[]", response.Text, StringComparison.Ordinal);
    }
}

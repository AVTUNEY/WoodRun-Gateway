using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewayEdgeTests(GrpcGatewayFixture fixture) : IClassFixture<GrpcGatewayFixture>
{
    private HttpClient Client => fixture.Proxy.Http;

    [Fact]
    public async Task Answers_preflight_requests_with_fixed_cors_headers()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Options, "/v1/messages/john_doe");

        Assert.Equal(200, response.Status);
        Assert.Equal("OK", response.Text);
        Assert.Equal("*", response.Header("Access-Control-Allow-Origin"));
        Assert.Equal("GET,POST,PATCH,DELETE", response.Header("Access-Control-Allow-Methods"));
        Assert.Equal("content-type", response.Header("Access-Control-Allow-Headers"));
        Assert.Equal("application/json", response.Header("Content-Type"));
    }

    [Fact]
    public async Task Marks_transcoded_responses_as_json_for_any_origin()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/john_doe");

        Assert.Equal("*", response.Header("Access-Control-Allow-Origin"));
        Assert.Equal("application/json", response.Header("Content-Type"));
    }

    [Fact]
    public async Task Rejects_an_http_method_without_bindings()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Put, "/v1/messages/john_doe");

        Assert.Equal(400, response.Status);
        Assert.Equal("failed to transcode .proto file Unknown method \"put\"", response.Text);
    }

    [Fact]
    public async Task Rejects_requests_when_no_proto_is_configured()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Get, "/v1/messages/john_doe", headers: ("Host", GrpcGatewayFixture.NoProtoHost));

        Assert.Equal(400, response.Status);
        Assert.Equal("transcoding requests require a .proto file defining the service", response.Text);
    }

    [Fact]
    public async Task Ignores_query_args_when_the_binding_maps_a_body()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/john_doe?boolean_test=true");

        GrpcGatewayProxyTests.AssertJson("""{"reply":"hello john_doe","boolean_test":false}""", response.Json);
    }

    [Fact]
    public async Task Ignores_nested_additional_bindings_like_the_reference()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/v1/messages/", """{"greeting":"x"}""");

        Assert.Equal(400, response.Status);
        Assert.Equal("failed to transcode .proto file Unknown path \"/v1/messages/\"", response.Text);
    }

    [Fact]
    public async Task Rejects_a_json_body_that_is_not_a_table()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/bounce", "\"text\"");

        Assert.Equal(400, response.Status);
        Assert.Equal("body must be a table", response.Text);
    }
}

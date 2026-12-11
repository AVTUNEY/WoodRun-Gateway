using System.Text.Json.Nodes;
using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcGateway;

public sealed class GrpcGatewayProxyTests(GrpcGatewayFixture fixture) : IClassFixture<GrpcGatewayFixture>
{
    private HttpClient Client => fixture.Proxy.Http;

    [Fact(DisplayName = "gRPC-Gateway [#off] #new Sets 'TE: trailers'")]
    public async Task Sets_te_trailers()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Post, "/v1/echo", contentType: "application/json", headers: ("Host", GrpcGatewayFixture.MockHost));

        Assert.Equal("trailers", response.Header("received-te"));
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] #new Ignores user-agent TE")]
    public async Task Ignores_user_agent_te()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Post, "/v1/echo", contentType: "application/json", headers: [("Host", GrpcGatewayFixture.MockHost), ("TE", "chunked")]);

        Assert.Equal("trailers", response.Header("received-te"));
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] main entrypoint")]
    public async Task Main_entrypoint()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/john_doe");

        Assert.Equal(200, response.Status);
        AssertJson("""{"reply":"hello john_doe","boolean_test":false}""", response.Json);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] additional binding")]
    public async Task Additional_binding()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/legacy/john_doe");

        Assert.Equal(200, response.Status);
        AssertJson("""{"reply":"hello john_doe","boolean_test":false}""", response.Json);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] removes unbound query args")]
    public async Task Removes_unbound_query_args()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/john_doe?arg1=1&arg2.test=2");

        Assert.Equal(200, response.Status);
        AssertJson("""{"reply":"hello john_doe","boolean_test":false}""", response.Json);
    }

    [Theory(DisplayName = "gRPC-Gateway [#off] boolean behavior")]
    [InlineData("true", true)]
    [InlineData("false", false)]
    [InlineData("0", false)]
    [InlineData("1", true)]
    public async Task Boolean_behavior(string value, bool expected)
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/legacy/john_doe?boolean_test=" + value);

        Assert.Equal(200, response.Status);
        AssertJson($$"""{"reply":"hello john_doe","boolean_test":{{(expected ? "true" : "false")}}}""", response.Json);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] unknown path")]
    public async Task Unknown_path()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/messages/john_doe/bai");

        Assert.Equal(400, response.Status);
        Assert.Equal("Bad Request", response.Reason);
        Assert.Equal("failed to transcode .proto file Unknown path \"/v1/messages/john_doe/bai\"", response.Text);
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] transforms grpc-status to HTTP status code")]
    public async Task Transforms_grpc_status()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/unknown/john_doe");

        Assert.Equal(500, response.Status);
        Assert.Equal("12", response.Header("grpc-status"));
    }

    [Fact(DisplayName = "gRPC-Gateway [#off] structured URI args")]
    public async Task Structured_uri_args()
    {
        var response = await GrpcRequests.GetAsync(Client, "/v1/grow/tail?hands.count=0&hands.endings=fingers&legs.count=4&legs.endings=toes&name=lizard&tail.count=0&tail.endings=tip");

        Assert.Equal(200, response.Status);
        AssertJson("""
            {"name":"lizard","hands":{"count":0,"endings":"fingers"},"legs":{"count":4,"endings":"toes"},"tail":{"count":1,"endings":"tip"}}
            """, response.Json);
    }

    internal static void AssertJson(string expected, JsonNode? actual) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), actual), $"expected {expected} but got {RawJson.Of(actual)}");
}

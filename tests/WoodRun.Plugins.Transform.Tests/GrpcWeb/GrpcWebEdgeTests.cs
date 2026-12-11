using System.Text;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcWeb;

public sealed class GrpcWebEdgeTests(GrpcWebFixture fixture) : IClassFixture<GrpcWebFixture>
{
    private HttpClient Client => fixture.Proxy.Http;

    [Fact]
    public async Task Answers_preflight_requests_with_the_configured_origin()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Options, "/hello.HelloService/SayHello", headers: ("Host", GrpcWebFixture.OriginHost));

        Assert.Equal(200, response.Status);
        Assert.Equal("OK", response.Text);
        Assert.Equal(GrpcWebFixture.AllowedOrigin, response.Header("Access-Control-Allow-Origin"));
        Assert.Equal("POST", response.Header("Access-Control-Allow-Methods"));
        Assert.Equal("content-type,x-grpc-web,x-user-agent", response.Header("Access-Control-Allow-Headers"));
        Assert.Equal("application/grpc-web-text+proto", response.Header("Content-Type"));
    }

    [Fact]
    public async Task Sets_the_configured_origin_on_proxied_responses()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/hello.HelloService/SayHello", """{"greeting":"heya"}""", ("Host", GrpcWebFixture.OriginHost));

        Assert.Equal(GrpcWebFixture.AllowedOrigin, response.Header("Access-Control-Allow-Origin"));
        Assert.Equal("application/json", response.Header("Content-Type"));
    }

    [Fact]
    public async Task Rejects_an_unknown_method_path()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/hello.HelloService/Nope", "{}");

        Assert.Equal(400, response.Status);
        Assert.Equal("Unknown path \"/hello.HelloService/Nope\"", response.Text);
    }

    [Fact]
    public async Task Requires_a_proto_for_anything_but_binary_messages()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Post, "/", Encoding.ASCII.GetBytes("{}"), "application/json", ("Host", GrpcWebFixture.MockHost));

        Assert.Equal(400, response.Status);
        Assert.Equal("transcoding requests require a .proto file defining the service", response.Text);
    }

    [Fact]
    public async Task Fails_with_a_server_error_on_invalid_json()
    {
        var response = await GrpcRequests.PostJsonAsync(Client, "/hello.HelloService/SayHello", "{");

        Assert.Equal(500, response.Status);
    }

    [Fact]
    public async Task Decodes_unpadded_base64_text_bodies()
    {
        var response = await GrpcRequests.SendAsync(Client, HttpMethod.Post, "/hello.HelloService/SayHello", Encoding.ASCII.GetBytes("AAAAAAYKBGhleWE"), "application/grpc-web-text");

        Assert.StartsWith("AAAAAAwKCmhlbGxvIGhleWE=", response.Text, StringComparison.Ordinal);
    }
}

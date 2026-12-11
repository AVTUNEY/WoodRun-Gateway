using System.Text;
using WoodRun.Core.Protobuf;
using WoodRun.Plugins.Transform.Tests.GrpcGateway;
using WoodRun.Plugins.Transform.Tests.Support;

namespace WoodRun.Plugins.Transform.Tests.GrpcWeb;

public sealed class GrpcWebProxyTests(GrpcWebFixture fixture) : IClassFixture<GrpcWebFixture>
{
    private const string SayHello = "/hello.HelloService/SayHello";
    private const string HelloRequestTextBody = "AAAAAAYKBGhleWE=";
    private const string HelloResponseTextBody = "AAAAAAwKCmhlbGxvIGhleWE=" + "gAAAAB5ncnBjLXN0YXR1czowDQpncnBjLW1lc3NhZ2U6DQo=";

    private static readonly byte[] _helloRequestBody = Convert.FromBase64String(HelloRequestTextBody);
    private static readonly byte[] _helloResponseBody =
        [.. Convert.FromBase64String("AAAAAAwKCmhlbGxvIGhleWE="), .. Convert.FromBase64String("gAAAAB5ncnBjLXN0YXR1czowDQpncnBjLW1lc3NhZ2U6DQo=")];

    [Fact(DisplayName = "gRPC-Web Proxying [#off] Sets 'TE: trailers'")]
    public async Task Sets_te_trailers()
    {
        var response = await GrpcRequests.SendAsync(fixture.Proxy.Http, HttpMethod.Post, "/", contentType: "application/grpc-web-text", headers: ("Host", GrpcWebFixture.MockHost));

        Assert.Equal("trailers", response.Header("received-te"));
    }

    [Fact(DisplayName = "gRPC-Web Proxying [#off] Ignores user-agent TE")]
    public async Task Ignores_user_agent_te()
    {
        var response = await GrpcRequests.SendAsync(fixture.Proxy.Http, HttpMethod.Post, "/", contentType: "application/grpc-web-text", headers: [("Host", GrpcWebFixture.MockHost), ("TE", "chunked")]);

        Assert.Equal("trailers", response.Header("received-te"));
    }

    [Theory(DisplayName = "gRPC-Web Proxying [#off] Call gRCP-base64")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Call_grpc_base64(bool https)
    {
        var response = await GrpcRequests.SendAsync(Client(https), HttpMethod.Post, SayHello, Encoding.ASCII.GetBytes(HelloRequestTextBody), "application/grpc-web-text");

        Assert.Equal(HelloResponseTextBody, response.Text);
        Assert.Equal("application/grpc-web-text", response.Header("Content-Type"));
    }

    [Theory(DisplayName = "gRPC-Web Proxying [#off] Call binary gRCP")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Call_binary_grpc(bool https)
    {
        var response = await GrpcRequests.SendAsync(Client(https), HttpMethod.Post, SayHello, _helloRequestBody, "application/grpc-web+proto");

        Assert.Equal(_helloResponseBody, response.Body);
    }

    [Fact(DisplayName = "gRPC-Web Proxying [#off] Call gRPC-Web JSON via HTTP")]
    public async Task Call_grpc_web_json()
    {
        var request = GrpcFrames.Frame(0, """{"greeting":"heya"}"""u8);

        var response = await GrpcRequests.SendAsync(fixture.Proxy.Http, HttpMethod.Post, SayHello, request, "application/grpc-web+json");

        byte[] expected = [.. GrpcFrames.Frame(0, """{"reply":"hello heya"}"""u8), .. GrpcFrames.Frame(0x80, "grpc-status:0\r\ngrpc-message:\r\n"u8)];
        Assert.Equal(expected, response.Body);
    }

    [Fact(DisplayName = "gRPC-Web Proxying [#off] Call plain JSON via HTTP")]
    public async Task Call_plain_json()
    {
        var response = await GrpcRequests.PostJsonAsync(fixture.Proxy.Http, SayHello, """{"greeting":"heya"}""");

        GrpcGatewayProxyTests.AssertJson("""{"reply":"hello heya"}""", response.Json);
    }

    [Fact(DisplayName = "gRPC-Web Proxying [#off] Pass stripped URI")]
    public async Task Pass_stripped_uri()
    {
        var response = await GrpcRequests.PostJsonAsync(fixture.Proxy.Http, "/prefix" + SayHello, """{"greeting":"heya"}""");

        GrpcGatewayProxyTests.AssertJson("""{"reply":"hello heya"}""", response.Json);
    }

    private HttpClient Client(bool https) => https ? fixture.Proxy.Https : fixture.Proxy.Http;
}

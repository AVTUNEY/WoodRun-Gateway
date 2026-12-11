using System.Net;
using System.Text;

namespace WoodRun.Host.Tests.Plugins;

public sealed class RequestSizeLimitingTests
{
    private const string Config = """
        {"_format_version":"3.0","routes":[{"name":"r","paths":["/"],"plugins":[
            {"name":"request-size-limiting","config":{"allowed_payload_size":10,"size_unit":"bytes"}},
            {"name":"request-termination","config":{"status_code":200,"message":"accepted"}}]}]}
        """;

    [Theory(DisplayName = "without Content-Length(chunked request body)")]
    [InlineData("small", HttpStatusCode.OK)]
    [InlineData("far too large", HttpStatusCode.RequestEntityTooLarge)]
    public async Task Counts_chunked_bodies(string body, HttpStatusCode expected)
    {
        await using var gateway = await TestGateway.StartAsync(Config);
        using var content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes(body)));
        using var request = new HttpRequestMessage(HttpMethod.Post, "/") { Content = content };
        request.Headers.TransferEncodingChunked = true;

        using var response = await gateway.Proxy.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Observability.Tests.Support;

internal static class ZipkinRequests
{
    private const string GrpcPath = "/hello.HelloService/SayHello";
    private const string JsonContentType = "application/json";

    private static readonly byte[] _greeting = [0, 0, 0, 0, 8, 10, 6, .. "world!"u8];
    private static readonly TimeSpan _streamTimeout = TimeSpan.FromSeconds(10);

    public static async Task<ZipkinProxyResponse> GetAsync(HttpClient client, string? host, string path, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (host is not null)
        {
            request.Headers.Host = host;
        }

        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var json = response.Content.Headers.ContentType?.MediaType == JsonContentType ? JsonNode.Parse(text) : null;
        return new ZipkinProxyResponse(response.StatusCode, json, response.Headers);
    }

    public static async Task<string?> GrpcAsync(Uri address, string authority, params (string Name, string Value)[] headers)
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, GrpcPath))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(_greeting),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
        request.Headers.Host = authority;
        request.Headers.TryAddWithoutValidation("te", "trailers");
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        return response.TrailingHeaders.TryGetValues("grpc-status", out var status) ? status.Single() : null;
    }

    public static async Task<string> StreamExchangeAsync(Uri address, string payload)
    {
        var token = TestContext.Current.CancellationToken;
        using var client = new TcpClient();
        await client.ConnectAsync(address.Host, address.Port, token);
        await using var stream = client.GetStream();
        await stream.WriteAsync(Encoding.UTF8.GetBytes(payload), token);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(_streamTimeout);
        return await reader.ReadToEndAsync(timeout.Token);
    }
}

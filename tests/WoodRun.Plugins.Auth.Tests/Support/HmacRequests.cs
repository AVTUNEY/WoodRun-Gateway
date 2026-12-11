using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.Support;

internal static class HmacRequests
{
    private const string GrpcPath = "/hello.HelloService/SayHello";

    private static readonly byte[] _greeting = [0, 0, 0, 0, 8, 10, 6, .. "world!"u8];

    public static Task<HmacResponse> GetAsync(HttpClient client, string host, string path, params (string Name, string Value)[] headers) =>
        SendAsync(client, HttpMethod.Get, host, path, null, headers);

    public static Task<HmacResponse> PostAsync(HttpClient client, string host, string path, string? body, params (string Name, string Value)[] headers) =>
        SendAsync(client, HttpMethod.Post, host, path, body, headers);

    public static async Task<HmacResponse> SendAsync(HttpClient client, HttpMethod method, string host, string path, string? body, (string Name, string Value)[] headers, Version? version = null)
    {
        using var request = new HttpRequestMessage(method, path) { Version = version ?? HttpVersion.Version11, VersionPolicy = HttpVersionPolicy.RequestVersionExact };
        request.Headers.Host = host;
        if (body is not null)
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        foreach (var (name, value) in headers)
        {
            if (!request.Headers.TryAddWithoutValidation(name, value))
            {
                request.Content ??= new ByteArrayContent([]);
                request.Content.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var challenge = response.Headers.WwwAuthenticate.Count > 0 ? response.Headers.GetValues("WWW-Authenticate").First() : null;
        return new HmacResponse(response.StatusCode, challenge, text.Length > 0 ? JsonNode.Parse(text) : null);
    }

    public static async Task<string?> GrpcAsync(Uri address, params (string Name, string Value)[] headers)
    {
        using var client = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(address, GrpcPath))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new ByteArrayContent(_greeting),
        };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/grpc");
        request.Headers.TryAddWithoutValidation("te", "trailers");
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        return response.TrailingHeaders.TryGetValues("grpc-status", out var trailer) ? trailer.Single()
            : response.Headers.TryGetValues("grpc-status", out var header) ? header.Single()
            : null;
    }
}

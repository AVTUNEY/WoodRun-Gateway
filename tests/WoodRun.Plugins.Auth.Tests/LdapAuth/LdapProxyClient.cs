using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal static class LdapProxyClient
{
    private const string GrpcPath = "/hello.HelloService/SayHello";

    private static readonly byte[] _greeting = [0, 0, 0, 0, 0];

    public static string Encode(string credentials) => Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));

    public static string Ldap(string credentials) => "ldap " + Encode(credentials);

    public static Task<LdapProxyResponse> GetAsync(HttpClient client, string host, params (string Name, string Value)[] headers) =>
        SendAsync(client, HttpMethod.Get, host, null, headers);

    public static async Task<LdapProxyResponse> SendAsync(HttpClient client, HttpMethod method, string host, HttpContent? content, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, "/request") { Content = content };
        request.Headers.Host = host;
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var challenge = response.Headers.TryGetValues("WWW-Authenticate", out var values) ? string.Join(", ", values) : null;
        return new LdapProxyResponse(response.StatusCode, challenge, body.StartsWith('{') ? JsonNode.Parse(body) : null);
    }

    public static async Task<(string? Status, string Body)> GrpcAsync(Uri address, params (string Name, string Value)[] headers)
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
        var body = Encoding.UTF8.GetString(await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
        var status = response.TrailingHeaders.TryGetValues("grpc-status", out var trailer) ? trailer.Single()
            : response.Headers.TryGetValues("grpc-status", out var header) ? header.Single() : null;
        return (status, body);
    }
}

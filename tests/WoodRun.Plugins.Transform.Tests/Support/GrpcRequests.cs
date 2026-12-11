using System.Net.Http.Headers;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class GrpcRequests
{
    public static async Task<GrpcResponse> SendAsync(HttpClient client, HttpMethod method, string path, byte[]? body = null, string? contentType = null, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = new ByteArrayContent(body);
        }

        if (contentType is not null)
        {
            request.Content ??= new ByteArrayContent([]);
            request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        }

        foreach (var (name, value) in headers)
        {
            if (name == "Host")
            {
                request.Headers.Host = value;
                continue;
            }

            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        return new GrpcResponse((int)response.StatusCode, response.ReasonPhrase, response.Headers, response.Content.Headers, bytes);
    }

    public static Task<GrpcResponse> GetAsync(HttpClient client, string path) => SendAsync(client, HttpMethod.Get, path);

    public static Task<GrpcResponse> PostJsonAsync(HttpClient client, string path, string json, params (string Name, string Value)[] headers) =>
        SendAsync(client, HttpMethod.Post, path, System.Text.Encoding.UTF8.GetBytes(json), "application/json", headers);
}

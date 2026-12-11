using System.Net.Http.Headers;

namespace WoodRun.Plugins.Serverless.Tests.Support;

internal static class ServerlessRequests
{
    public static async Task<ServerlessResponse> SendAsync(HttpClient client, HttpMethod method, string host, string path, string? body = null, string? contentType = null, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Host = host;
        if (body is not null)
        {
            request.Content = new StringContent(body);
            request.Content.Headers.ContentType = contentType is null ? null : MediaTypeHeaderValue.Parse(contentType);
        }

        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var bytes = await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
        return new ServerlessResponse(response.StatusCode, response, bytes);
    }

    public static Task<ServerlessResponse> GetAsync(HttpClient client, string host, string path) =>
        SendAsync(client, HttpMethod.Get, host, path);
}

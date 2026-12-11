using System.Net;
using System.Text;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class WebhooksRequests
{
    public const string JsonBody = """{"foo":"bar"}""";

    public static async Task<WebhooksResponse> PostAsync(HttpClient client, string host, string? body, params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/");
        request.Headers.Host = host;
        request.Content = body is null ? null : new StringContent(body, Encoding.UTF8, "application/json");
        foreach (var (name, value) in headers)
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return new WebhooksResponse(response.StatusCode, text);
    }

    public static Task<WebhooksResponse> PostAsync(HttpClient client, string? body, params (string Name, string Value)[] headers) =>
        PostAsync(client, WebhooksAccessConfig.DefaultHost, body, headers);
}

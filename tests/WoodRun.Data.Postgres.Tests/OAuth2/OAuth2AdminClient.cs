using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Tests.OAuth2;

internal sealed class OAuth2AdminClient(HttpClient admin)
{
    public async Task<(int Status, JsonObject? Body)> SendAsync(HttpMethod method, string path, JsonObject? body = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        using var response = await admin.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return ((int)response.StatusCode, text.Length == 0 ? null : JsonNode.Parse(text)!.AsObject());
    }

    public async Task<JsonObject> ExpectAsync(int status, HttpMethod method, string path, JsonObject? body = null)
    {
        var (actual, json) = await SendAsync(method, path, body);
        Assert.True(status == actual, json?.ToJsonString());
        return json ?? [];
    }

    private static readonly System.Text.Json.JsonSerializerOptions _unescaped = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Fields(JsonObject body) => body["fields"]!.ToJsonString(_unescaped);
}

using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

internal static class OAuth2Assert
{
    public static string Sorted(JsonObject json) =>
        new JsonObject([.. json.OrderBy(static pair => pair.Key, StringComparer.Ordinal).Select(static pair => KeyValuePair.Create(pair.Key, pair.Value?.DeepClone()))]).ToJsonString();

    public static string Error(string error, string description, string? state = null)
    {
        var json = new JsonObject { ["error"] = error, ["error_description"] = description };
        if (state is not null)
        {
            json["state"] = state;
        }

        return json.ToJsonString();
    }

    public static async Task JsonAsync(HttpResponseMessage response, int status, string expected)
    {
        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal(expected, Sorted(await OAuth2Gateway.JsonAsync(response)));
    }

    public static void NoStore(HttpResponseMessage response)
    {
        Assert.Equal("no-store", response.Headers.CacheControl!.ToString());
        Assert.Equal("no-cache", response.Headers.Pragma.ToString());
    }

    public static string? Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;

    public static async Task<JsonObject> UpstreamAsync(HttpResponseMessage response)
    {
        Assert.Equal(200, (int)response.StatusCode);
        return await OAuth2Gateway.JsonAsync(response);
    }
}

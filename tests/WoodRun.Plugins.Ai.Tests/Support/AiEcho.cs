using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiEcho
{
    public static async Task<JsonObject> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return JsonNode.Parse(text)!.AsObject();
    }

    public static async Task<JsonObject> SentBodyAsync(HttpResponseMessage response)
    {
        var echo = await ReadAsync(response);
        return JsonNode.Parse(echo["post_data"]!["text"]!.GetValue<string>())!.AsObject();
    }
}

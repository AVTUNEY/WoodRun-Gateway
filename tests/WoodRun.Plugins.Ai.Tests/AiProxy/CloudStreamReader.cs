using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

internal static class CloudStreamReader
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];

    public static async Task<string> BodyAsync(HttpResponseMessage response) =>
        await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

    public static IEnumerable<JsonNode> Events(string body)
    {
        foreach (var line in body.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            if (Parse(line.Length > 6 ? line[6..] : "") is { } parsed)
            {
                yield return parsed;
            }
        }
    }

    private static JsonNode? Parse(string text)
    {
        try
        {
            return JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

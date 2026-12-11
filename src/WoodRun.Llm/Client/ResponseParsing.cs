using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Client;

internal static class ResponseParsing
{
    public static JsonNode? Parse(string body)
    {
        try
        {
            return JsonNode.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

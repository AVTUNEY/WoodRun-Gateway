using System.Text.Json.Nodes;
using WoodRun.Configuration;

namespace WoodRun.Host.Hosting;

internal static class ConfigurationJson
{
    public static JsonObject From(WoodRunConfiguration configuration)
    {
        var json = new JsonObject();
        foreach (var (name, value) in configuration.ToRedactedValues().OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            json[name] = ToNode(value);
        }

        return json;
    }

    private static JsonNode? ToNode(ConfigurationValue value) => value switch
    {
        StringValue text => text.Value,
        NumberValue number => number.Value,
        BooleanValue boolean => boolean.Value,
        ListValue list => new JsonArray([.. list.Items.Select(static item => (JsonNode?)item)]),
        _ => null,
    };
}

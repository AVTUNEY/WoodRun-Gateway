using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Export;

internal static class DeprecationJson
{
    public static JsonObject Render(Deprecation deprecation)
    {
        var json = new JsonObject();
        if (deprecation.Message is { } message)
        {
            json["message"] = message;
        }

        if (deprecation.RemovalInVersion is { } version)
        {
            json["removal_in_version"] = version;
        }

        if (deprecation.OldDefault is { } oldDefault)
        {
            json["old_default"] = JsonValues.Literal(oldDefault, false);
        }

        if (deprecation.ReplacedWith is { } replacements)
        {
            json["replaced_with"] = new JsonArray([.. replacements.Select(static replacement => (JsonNode?)new JsonObject { ["path"] = JsonValues.Strings(replacement.Path) })]);
        }

        return json;
    }
}

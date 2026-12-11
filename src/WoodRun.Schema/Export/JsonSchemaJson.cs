using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Export;

internal static class JsonSchemaJson
{
    public static JsonObject Render(JsonSchemaOptions options)
    {
        var json = new JsonObject();
        if (options.ParentSubschemaKey is { } key)
        {
            json["parent_subschema_key"] = key;
        }

        if (options.Namespace is { } name)
        {
            json["namespace"] = name;
        }

        if (options.Optional)
        {
            json["optional"] = true;
        }

        return json;
    }
}

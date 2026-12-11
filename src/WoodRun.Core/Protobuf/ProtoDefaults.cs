using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal static class ProtoDefaults
{
    public static void Apply(ProtoMessage message, JsonObject table)
    {
        foreach (var field in message.Fields)
        {
            if (field.OneofName is null && ValueFor(field) is { } value)
            {
                table[field.Name] = value;
            }
        }
    }

    public static JsonNode? ValueFor(ProtoField field)
    {
        if (field.IsMap)
        {
            return new JsonObject();
        }

        if (field.IsRepeated)
        {
            return new JsonArray();
        }

        return field.Kind switch
        {
            ProtoValueKind.Message => null,
            ProtoValueKind.Enum => field.Enum!.NameOf(0) is { } name ? JsonValue.Create(name) : JsonValue.Create(0.0),
            ProtoValueKind.String or ProtoValueKind.Bytes => JsonValue.Create(""),
            ProtoValueKind.Bool => JsonValue.Create(false),
            _ => JsonValue.Create(0.0),
        };
    }
}

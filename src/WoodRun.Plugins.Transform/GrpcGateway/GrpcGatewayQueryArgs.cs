using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Protobuf;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static class GrpcGatewayQueryArgs
{
    private const string BoolType = "bool";

    public static void Apply(ProtoSchema schema, JsonObject payload, QueryArgs query, string inputType)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var argument in query.Arguments)
        {
            if (seen.Add(argument.Name))
            {
                Add(schema, payload, argument.Name, ValueOf(query.Get(argument.Name)), inputType);
            }
        }
    }

    private static JsonNode ValueOf(QueryValue value)
    {
        if (!value.IsMultiple)
        {
            return Scalar(value.Values[0]);
        }

        var items = new JsonArray();
        foreach (var item in value.Values)
        {
            items.Add((JsonNode)Scalar(item));
        }

        return items;
    }

    private static JsonValue Scalar(string? value) => value is null ? JsonValue.Create(true) : JsonValue.Create(GrpcGatewayByteStrings.From(value));

    private static void Add(ProtoSchema schema, JsonObject payload, string path, JsonNode value, string inputType)
    {
        var table = payload;
        var messageType = inputType;
        var segments = path.Split('.');
        for (var index = 0; index < segments.Length; index++)
        {
            var key = segments[index];
            if (key.Length == 0)
            {
                continue;
            }

            if (schema.FieldTypeName(messageType, key) is not { } fieldType)
            {
                return;
            }

            messageType = fieldType;

            if (index == segments.Length - 1)
            {
                table[key] = Fixed(value, messageType);
                return;
            }

            if (table[key] is not JsonObject nested)
            {
                if (table[key] is not null)
                {
                    return;
                }

                nested = [];
                table[key] = nested;
            }

            table = nested;
        }
    }

    private static JsonNode Fixed(JsonNode value, string type)
    {
        if (type != BoolType)
        {
            return value;
        }

        var isFalse = value is JsonValue scalar && scalar.GetValueKind() == JsonValueKind.String && scalar.GetValue<string>() is "0" or "false";
        return JsonValue.Create(!isFalse);
    }
}

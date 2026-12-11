using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Schema.Export;

public static class SchemaJson
{
    private const string FieldsKey = "fields";
    private const string EntityChecksKey = "entity_checks";

    public static JsonObject Render(SchemaDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new JsonObject
        {
            [FieldsKey] = Fields(definition.Fields),
            [EntityChecksKey] = Checks(definition.EntityChecks),
        };
    }

    public static JsonArray RenderFields(IEnumerable<FieldDefinition> fields) => Fields(fields);

    public static JsonArray RenderChecks(IReadOnlyList<EntityCheck>? checks) => Checks(checks);

    internal static JsonArray Fields(IEnumerable<FieldDefinition> fields) =>
        [.. fields.Select(static field => (JsonNode?)new JsonObject { [field.Name] = FieldJson.Render(field) })];

    internal static JsonArray Checks(IReadOnlyList<EntityCheck>? checks) =>
        [.. (checks ?? []).Select(static check => (JsonNode?)EntityCheckJson.Render(check))];
}

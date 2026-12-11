using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal sealed class SchemaScope(EntitySchema schema, EntitySchema? subschema, ValidationRun run) : IFieldScope
{
    private readonly FieldValidator _validator = new(run);

    public EntitySchema Schema { get; } = schema;

    public ValidationRun Run { get; } = run;

    public FieldDefinition? FindField(string path) => FieldPath.FindField(FindTopLevel, path);

    public ErrorValue? ValidateField(FieldDefinition field, JsonNode? value) => _validator.Validate(field, value);

    private FieldDefinition? FindTopLevel(string name) =>
        subschema?.FieldsByName.GetValueOrDefault(name) ?? Schema.FieldsByName.GetValueOrDefault(name);
}

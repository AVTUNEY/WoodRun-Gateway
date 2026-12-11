using WoodRun.Schema.Definitions;

namespace WoodRun.Schema.Entities;

internal sealed record EntityRegistration(SchemaDefinition Definition, IReadOnlyList<KeyValuePair<string, SchemaDefinition>> Subschemas)
{
    public static EntityRegistration Plain(SchemaDefinition definition) => new(definition, []);
}

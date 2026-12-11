using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Admin.Entities;

internal sealed class AdminEntity(EntitySchema schema)
{
    public const string IdField = "id";
    public const string TagsField = "tags";

    public EntitySchema Schema { get; } = schema;

    public string Name { get; } = schema.Name ?? "";

    public string CollectionName { get; } = schema.Definition.AdminApiName ?? schema.Name ?? "";

    public string NestedCollectionName { get; } = schema.Definition.AdminApiNestedName ?? schema.Definition.AdminApiName ?? schema.Name ?? "";

    public string? EndpointKey { get; } = schema.Definition.EndpointKey;

    public bool HasTags { get; } = schema.FieldsByName.ContainsKey(TagsField);

    public IReadOnlyList<FieldDefinition> ForeignFields { get; } =
        [.. schema.Fields.Where(static field => field.Type == FieldType.Foreign && field.Reference is not null)];

    public FieldDefinition? FindForeignField(string name) =>
        ForeignFields.FirstOrDefault(field => string.Equals(field.Name, name, StringComparison.Ordinal));

    public FieldDefinition? FindForeignFieldTo(string entityName) =>
        ForeignFields.LastOrDefault(field => string.Equals(field.Reference, entityName, StringComparison.Ordinal));
}

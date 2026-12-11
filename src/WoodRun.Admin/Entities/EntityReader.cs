using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Snapshots;
using WoodRun.Schema.Definitions;

namespace WoodRun.Admin.Entities;

internal sealed class EntityReader(ConfigSnapshot snapshot, EntityCatalog catalog)
{
    private const string TtlField = "ttl";
    private const string NameField = "name";

    public ConfigSnapshot Snapshot { get; } = snapshot;

    public EntityCatalog Catalog { get; } = catalog;

    public JsonElement? FindById(AdminEntity entity, string id) => Snapshot.FindTable(entity.Name)?.FindJsonById(id);

    public JsonElement? FindByEndpointKey(AdminEntity entity, string key) =>
        Snapshot.FindTable(entity.Name)?.FindJsonByEndpointKey(key);

    public JsonElement? FindByField(AdminEntity entity, string field, string value) =>
        (Snapshot.FindTable(entity.Name)?.JsonRows ?? []).Cast<JsonElement?>().FirstOrDefault(row =>
            row!.Value.TryGetProperty(field, out var property) && property.ValueKind == JsonValueKind.String && property.GetString() == value);

    public IReadOnlyList<JsonElement> RowsSortedById(AdminEntity entity) =>
        [.. (Snapshot.FindTable(entity.Name)?.JsonRows ?? []).OrderBy(static row => IdOf(row), StringComparer.Ordinal)];

    public IReadOnlyList<JsonElement> ChildrenSortedById(AdminEntity child, string foreignField, string parentId) =>
        [.. RowsSortedById(child).Where(row => ForeignIdOf(row, foreignField) == parentId)];

    public static string IdOf(JsonElement row) =>
        row.TryGetProperty(AdminEntity.IdField, out var id) && id.ValueKind == JsonValueKind.String ? id.GetString()! : "";

    public static string? ForeignIdOf(JsonElement row, string foreignField) =>
        row.TryGetProperty(foreignField, out var reference)
        && reference.ValueKind == JsonValueKind.Object
        && reference.TryGetProperty(AdminEntity.IdField, out var id)
        && id.ValueKind == JsonValueKind.String
            ? id.GetString()
            : null;

    public JsonObject Render(AdminEntity entity, JsonElement row)
    {
        var rendered = new JsonObject();
        foreach (var property in row.EnumerateObject())
        {
            if (entity.Schema.FieldsByName.TryGetValue(property.Name, out var field))
            {
                rendered[property.Name] = SelectValue(field, property.Value);
            }
            else if (property.Name == TtlField && entity.Schema.Definition.Ttl)
            {
                rendered[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }
        }

        if (entity.Name == EntityCatalog.Certificates)
        {
            rendered[EntityCatalog.Snis] = SniNames(IdOf(row));
        }

        return rendered;
    }

    public JsonArray SniNames(string certificateId)
    {
        var snis = Catalog.Get(EntityCatalog.Snis);
        var names = ChildrenSortedById(snis, "certificate", certificateId)
            .Select(static sni => sni.TryGetProperty(NameField, out var name) ? name.GetString() ?? "" : "")
            .Order(StringComparer.Ordinal);
        return new JsonArray([.. names.Select(static name => (JsonNode?)JsonValue.Create(name))]);
    }

    private static JsonNode? SelectValue(FieldDefinition field, JsonElement value)
    {
        if (field.Type == FieldType.String && (field.LenMin ?? 1) > 0
            && value.ValueKind == JsonValueKind.String && value.GetString()!.Length == 0)
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.Null ? null : JsonNode.Parse(value.GetRawText());
    }
}

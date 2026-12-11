using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Schema;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Flattening;

internal sealed class FlatEntityBuilder(DeclarativeSchema schema, ReferenceIndex index)
{
    private const string IdField = "id";
    private const string TtlField = "ttl";
    private const string WorkspaceSeparator = ":";

    private ErrorTree? _errors;

    public (OrderedDictionary<string, OrderedDictionary<string, JsonObject>>? Entities, ErrorTree? Errors) Build()
    {
        var entities = new OrderedDictionary<string, OrderedDictionary<string, JsonObject>>(StringComparer.Ordinal);
        foreach (var entity in schema.KnownEntities)
        {
            if (index.FindIds(entity) is { } ids)
            {
                entities[entity] = BuildEntity(entity, ids);
            }
        }

        return _errors is null ? (entities, null) : (null, _errors);
    }

    private OrderedDictionary<string, JsonObject> BuildEntity(string entity, EntityIds ids)
    {
        var entitySchema = schema.Entity(entity);
        var uniques = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var rows = new OrderedDictionary<string, JsonObject>(StringComparer.Ordinal);
        foreach (var id in ids.Order)
        {
            var entry = ids.Get(id);
            var flat = new JsonObject();
            foreach (var field in entitySchema.EachField(entry))
            {
                CopyField(field, entry, flat);
                if (field.Unique)
                {
                    CheckUnique(entity, entitySchema, field, entry, flat, id, uniques);
                }
            }

            if (entitySchema.Definition.Ttl && entry[TtlField] is { } ttl)
            {
                flat[TtlField] = ttl.DeepClone();
            }

            rows[id] = flat;
        }

        return rows;
    }

    private void CopyField(FieldDefinition field, JsonObject entry, JsonObject flat)
    {
        if (field.Type == FieldType.Foreign && LuaText.AsString(entry[field.Name]) is { } name)
        {
            var found = index.Find(ReferenceIndex.WorkspaceOf(entry), name, field.Reference!);
            if (found is not null)
            {
                flat[field.Name] = PrimaryKeys.Extract(schema.Entity(field.Reference!), found);
            }

            return;
        }

        if (entry.TryGetPropertyValue(field.Name, out var value))
        {
            flat[field.Name] = value?.DeepClone();
        }
    }

    private void CheckUnique(string entity, EntitySchema entitySchema, FieldDefinition field, JsonObject entry, JsonObject flat, string id, Dictionary<string, HashSet<string>> uniques)
    {
        if (flat[field.Name] is not { } value)
        {
            return;
        }

        if (!uniques.TryGetValue(field.Name, out var seen))
        {
            seen = new HashSet<string>(StringComparer.Ordinal);
            uniques[field.Name] = seen;
        }

        if (seen.Add(UniqueKey(entitySchema, entry, field, value)))
        {
            return;
        }

        var endpointKey = entitySchema.Definition.EndpointKey;
        var key = (endpointKey is null ? null : LuaText.AsString(flat[endpointKey])) ?? id;
        _errors ??= new ErrorTree();
        var replaced = new ErrorTree();
        replaced.Set(key, ReferenceValidator.UniquenessMessage(entity, field.Name, LuaText.ToText(value)));
        _errors.Set(entity, replaced);
    }

    private static string UniqueKey(EntitySchema entitySchema, JsonObject entry, FieldDefinition field, JsonNode value)
    {
        if (!entitySchema.Definition.Workspaceable || field.UniqueAcrossWorkspaces)
        {
            return LuaText.AsString(value) ?? CjsonText.Encode(value);
        }

        var keyValue = value is JsonObject foreign ? foreign[IdField] : value;
        return ReferenceIndex.WorkspaceOf(entry) + WorkspaceSeparator + LuaText.ToText(keyValue);
    }
}

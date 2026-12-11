using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Schema;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Flattening;

internal static class UuidKeys
{
    private const string Separator = ":";
    private const string CascadeOnDelete = "cascade";

    public static (string? PrimaryKeyName, string? Key) Find(DeclarativeSchema declarative, string entity, JsonObject item, EntityList list)
    {
        var schema = declarative.Entity(entity);
        if (schema.PrimaryKey.Count != 1)
        {
            return (null, null);
        }

        var primaryKeyName = schema.PrimaryKey[0];
        if (item.ContainsKey(primaryKeyName) || schema.FieldsByName.GetValueOrDefault(primaryKeyName)?.Uuid != true)
        {
            return (null, null);
        }

        if (schema.Definition.CacheKey is { } cacheKey)
        {
            return (primaryKeyName, CacheKey(entity, item, schema, cacheKey, list));
        }

        var endpointKey = schema.Definition.EndpointKey;
        if (endpointKey is not null && item.TryGetPropertyValue(endpointKey, out var endpointValue))
        {
            return (primaryKeyName, EndpointKey(declarative, schema, item, endpointKey, endpointValue, list.ParentKey));
        }

        return (primaryKeyName, null);
    }

    private static string? CacheKey(string entity, JsonObject item, EntitySchema schema, IReadOnlyList<string> cacheKey, EntityList list)
    {
        var parts = new List<string> { entity, ReferenceIndex.WorkspaceOf(item) };
        foreach (var name in cacheKey)
        {
            var field = schema.FieldsByName[name];
            if (field.Auto)
            {
                return null;
            }

            if (item.TryGetPropertyValue(name, out var value))
            {
                if (LuaText.AsString(value) is { } text)
                {
                    parts.Add(text);
                }

                continue;
            }

            if (MissingPart(name, field.Required, list) is not { } part)
            {
                return null;
            }

            parts.Add(part);
        }

        return string.Join(Separator, parts);
    }

    private static string? MissingPart(string name, bool required, EntityList list)
    {
        if (name == list.ChildKey)
        {
            return PrimaryKeys.SingleId(list.ParentKey);
        }

        return required ? null : "";
    }

    private static string? EndpointKey(DeclarativeSchema declarative, EntitySchema schema, JsonObject item, string endpointKey, JsonNode? value, JsonObject? parentKey)
    {
        if (LuaText.AsString(value) is not { } key)
        {
            return null;
        }

        var field = schema.FieldsByName[endpointKey];
        if (field.Unique)
        {
            return key;
        }

        foreach (var foreign in schema.EachField(item).Where(static field => field.Type == FieldType.Foreign && field.OnDelete == CascadeOnDelete))
        {
            key += parentKey is null
                ? Separator + LuaText.ToText(item[foreign.Name])
                : string.Concat(declarative.Entity(foreign.Reference!).PrimaryKey.Select(name => Separator + LuaText.ToText(parentKey[name])));
        }

        return field.UniqueAcrossWorkspaces ? key : key + Separator + ReferenceIndex.WorkspaceOf(item);
    }
}

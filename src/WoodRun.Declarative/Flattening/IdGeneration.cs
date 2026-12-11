using System.Text.Json.Nodes;
using WoodRun.Declarative.Ids;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Schema;
using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Flattening;

internal sealed class IdGeneration(DeclarativeSchema schema, EntityIdGenerator ids)
{
    public void GenerateIds(JsonObject input, string? parentEntity = null)
    {
        foreach (var list in EntityLists.Of(schema, input, parentEntity))
        {
            for (var index = 0; index < list.Items.Count; index++)
            {
                if (list.Items[index] is not JsonObject item)
                {
                    continue;
                }

                var (primaryKeyName, key) = UuidKeys.Find(schema, list.Entity, item, list);
                if (primaryKeyName is not null && key is not null)
                {
                    item = item.DeepClone().AsObject();
                    item[primaryKeyName] = ids.Generate(list.Entity, key);
                    list.Items[index] = item;
                }

                GenerateIds(item, list.Entity);
            }
        }
    }

    public void PopulateIdsForValidation(JsonObject input)
    {
        var index = new ReferenceIndex();
        PopulateIds(input, null, index);
        foreach (var (entity, entries) in index.EntitiesById)
        {
            var entitySchema = schema.Entity(entity);
            foreach (var entry in entries.Items)
            {
                ResolveForeignNames(entitySchema, entry, index);
            }
        }
    }

    private void PopulateIds(JsonObject input, string? parentEntity, ReferenceIndex index)
    {
        foreach (var list in EntityLists.Of(schema, input, parentEntity))
        {
            var entitySchema = schema.Entity(list.Entity);
            foreach (var item in list.Items.OfType<JsonObject>())
            {
                var (primaryKeyName, key) = UuidKeys.Find(schema, list.Entity, item, list);
                if (primaryKeyName is not null && !LuaText.IsTruthy(item, primaryKeyName))
                {
                    item[primaryKeyName] = key is null ? Guid.NewGuid().ToString() : ids.Generate(list.Entity, key);
                }

                PopulateIds(item, list.Entity, index);
                index.Ids(list.Entity).Set(PrimaryKeys.ToKeyString(entitySchema, item), item);
                if (entitySchema.Definition.EndpointKey is { } endpointKey && LuaText.AsString(item[endpointKey]) is { } endpoint)
                {
                    index.AddKey(entitySchema, item, list.Entity, endpoint);
                }

                if (list.ParentKey is not null && list.ChildKey is not null && !LuaText.IsTruthy(item, list.ChildKey))
                {
                    item[list.ChildKey] = list.ParentKey.DeepClone();
                }
            }
        }
    }

    private void ResolveForeignNames(EntitySchema entitySchema, JsonObject entry, ReferenceIndex index)
    {
        foreach (var field in entitySchema.EachField(entry).Where(static field => field.Type == FieldType.Foreign))
        {
            if (LuaText.AsString(entry[field.Name]) is not { } name)
            {
                continue;
            }

            var found = index.Find(ReferenceIndex.WorkspaceOf(entry), name, field.Reference!);
            if (found is not null)
            {
                entry[field.Name] = PrimaryKeys.Extract(schema.Entity(field.Reference!), found);
            }
        }
    }
}

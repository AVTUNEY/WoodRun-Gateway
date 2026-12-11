using System.Text.Json.Nodes;
using WoodRun.Declarative.Schema;

namespace WoodRun.Declarative.Flattening;

internal static class EntityLists
{
    public static IEnumerable<EntityList> Of(DeclarativeSchema schema, JsonObject input, string? parentEntity)
    {
        foreach (var entity in schema.KnownEntities)
        {
            if (input[entity] is not JsonArray items)
            {
                continue;
            }

            if (parentEntity is null)
            {
                yield return new EntityList(entity, items, null, null);
                continue;
            }

            var parentSchema = schema.Entity(parentEntity);
            if (parentSchema.FieldsByName.TryGetValue(entity, out var field) && !field.Transient)
            {
                continue;
            }

            var parentKey = PrimaryKeys.Extract(parentSchema, input);
            yield return new EntityList(entity, items, parentKey, schema.Relations.ChildKey(parentEntity, entity));
        }
    }
}

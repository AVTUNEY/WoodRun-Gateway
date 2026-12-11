using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Errors;

internal sealed class ErrorFlattener(ForeignRelationships relationships)
{
    private const string IdField = "id";

    private readonly JsonArray _flattened = [];

    public static JsonArray Flatten(ForeignRelationships relationships, JsonObject input, ErrorTree errors)
    {
        var flattener = new ErrorFlattener(relationships);
        foreach (var (key, sectionErrors) in ErrorDrain.Drain(errors))
        {
            var entities = key.IsIndex ? null : input[key.Name!];
            if (sectionErrors is not ErrorTree section || entities is not (JsonArray or JsonObject))
            {
                errors.Set(key, sectionErrors);
                continue;
            }

            foreach (var (index, entityErrors) in ErrorDrain.Drain(section))
            {
                if (EntityAt(entities, index) is { } entity)
                {
                    flattener.AddEntityErrors(key.Name!, entity, entityErrors);
                }
                else
                {
                    section.Set(index, entityErrors);
                }
            }
        }

        return flattener._flattened;
    }

    private static JsonObject? EntityAt(JsonNode entities, ErrorKey key) => entities switch
    {
        JsonArray array when key.IsIndex && key.Index >= 1 && key.Index <= array.Count => array[key.Index - 1] as JsonObject,
        JsonObject table when !key.IsIndex => table[key.Name!] as JsonObject,
        _ => null,
    };

    private static JsonObject? MakePrimaryKey(JsonObject entity) =>
        FlattenedEntry.ValidId(entity[IdField]) is { } id ? new JsonObject { [IdField] = id } : null;

    private void AddEntityErrors(string entityType, JsonObject entity, ErrorValue? errorValue)
    {
        var errors = errorValue switch
        {
            ErrorMessage message => EntityMessage(message),
            ErrorTree { IsEmpty: false } tree => tree,
            _ => null,
        };
        if (errors is null)
        {
            return;
        }

        var entityKey = MakePrimaryKey(entity);
        foreach (var relationship in relationships.For(entityType))
        {
            if (relationship.Entity == entityType)
            {
                FlattenOwned(entity, errors, relationship);
            }
            else
            {
                FlattenChildren(entity, entityKey, errors, relationship);
            }
        }

        if (!errors.IsEmpty && ErrorCategories.Categorize(errors) is { Count: > 0 } categorized)
        {
            _flattened.Add((JsonNode)FlattenedEntry.Create(entityType, entity, categorized));
        }
    }

    private void FlattenOwned(JsonObject entity, ErrorTree errors, ForeignRelationship relationship)
    {
        if (entity[relationship.Field] is not JsonObject value)
        {
            return;
        }

        var fieldErrors = errors[relationship.Field];
        entity[relationship.Field] = MakePrimaryKey(value);
        if (entity[relationship.Field] is null)
        {
            entity.Remove(relationship.Field);
        }

        errors.Set(relationship.Field, (ErrorValue?)null);
        AddEntityErrors(relationship.Reference, value, fieldErrors);
    }

    private void FlattenChildren(JsonObject entity, JsonObject? entityKey, ErrorTree errors, ForeignRelationship relationship)
    {
        if (entity[relationship.Entity] is not { } children || children is not (JsonArray or JsonObject))
        {
            return;
        }

        var childErrors = errors[relationship.Entity];
        entity.Remove(relationship.Entity);
        errors.Set(relationship.Entity, (ErrorValue?)null);
        if (childErrors is null || children is not JsonArray items)
        {
            return;
        }

        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is not JsonObject item)
            {
                continue;
            }

            if (!item.ContainsKey(relationship.Field) && entityKey is not null)
            {
                item[relationship.Field] = entityKey.DeepClone();
            }

            AddEntityErrors(relationship.Entity, item, (childErrors as ErrorTree)?[index + 1]);
        }
    }

    private static ErrorTree EntityMessage(ErrorMessage message)
    {
        var tree = new ErrorTree();
        tree.Set(ErrorTree.EntityKey, message);
        return tree;
    }
}

using WoodRun.Declarative.Schema;

namespace WoodRun.Declarative.Errors;

internal sealed class ForeignRelationships
{
    private readonly Dictionary<string, List<ForeignRelationship>> _byEntity = new(StringComparer.Ordinal);

    public ForeignRelationships(DeclarativeSchema schema)
    {
        foreach (var entity in schema.KnownEntities)
        {
            foreach (var field in EntityRelations.ForeignFields(schema.Entity(entity)))
            {
                Add(new ForeignRelationship(field.Name, entity, field.Reference!));
            }
        }
    }

    public void Add(ForeignRelationship relationship)
    {
        Of(relationship.Entity).Add(relationship);
        Of(relationship.Reference).Add(relationship);
    }

    public IReadOnlyList<ForeignRelationship> For(string entity) =>
        _byEntity.TryGetValue(entity, out var relationships) ? relationships : [];

    private List<ForeignRelationship> Of(string entity)
    {
        if (!_byEntity.TryGetValue(entity, out var relationships))
        {
            relationships = [];
            _byEntity[entity] = relationships;
        }

        return relationships;
    }
}

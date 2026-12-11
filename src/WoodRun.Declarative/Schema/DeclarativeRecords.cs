using WoodRun.Schema;
using WoodRun.Schema.Definitions;

namespace WoodRun.Declarative.Schema;

internal sealed class DeclarativeRecords
{
    public const string CommentField = "_comment";
    public const string IgnoreField = "_ignore";

    private readonly SchemaRegistry _registry;
    private readonly bool _includeForeign;
    private readonly Dictionary<string, List<string>> _children = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EntitySchema> _nested = new(StringComparer.Ordinal);

    public DeclarativeRecords(SchemaRegistry registry, IReadOnlyList<string> knownEntities, bool includeForeign)
    {
        _registry = registry;
        _includeForeign = includeForeign;
        for (var index = knownEntities.Count - 1; index >= 0; index--)
        {
            var entity = knownEntities[index];
            foreach (var field in EntityRelations.ForeignFields(Entity(entity)))
            {
                ChildrenOf(field.Reference!).Add(entity);
            }
        }
    }

    public static IReadOnlyList<FieldDefinition> ExtraAttributes { get; } =
    [
        new FieldDefinition { Name = CommentField, Type = FieldType.String },
        new FieldDefinition { Name = IgnoreField, Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.Any } },
    ];

    public FieldDefinition TopLevelArray(string entity) => ArrayOf(entity, TopLevel(entity));

    private EntitySchema TopLevel(string entity) => Create(entity, TopLevelField);

    private EntitySchema Nested(string entity)
    {
        if (!_nested.TryGetValue(entity, out var schema))
        {
            schema = Create(entity, NestedField);
            _nested[entity] = schema;
        }

        return schema;
    }

    private EntitySchema Create(string entity, Func<FieldDefinition, FieldDefinition> mapField)
    {
        var source = Entity(entity);
        var fields = source.Fields.Select(mapField)
            .Concat(ExtraAttributes)
            .Concat(ChildrenOf(entity).Select(child => ArrayOf(child, Nested(child))));
        var definition = source.Definition with
        {
            Name = null,
            PrimaryKey = [],
            EndpointKey = null,
            CacheKey = null,
            Fields = [.. fields],
        };
        var record = EntitySchema.Create(definition, _registry);
        foreach (var (key, subschema) in source.Subschemas)
        {
            var error = record.NewSubschema(key, subschema.Definition with { Fields = [.. subschema.Definition.Fields.Select(mapField)] });
            if (error is not null)
            {
                throw new InvalidOperationException($"{entity}: {error}");
            }
        }

        return record;
    }

    private FieldDefinition TopLevelField(FieldDefinition field) =>
        field.Type != FieldType.Foreign || _includeForeign
            ? field
            : field with { Type = FieldType.String, Reference = null, OnDelete = null };

    private FieldDefinition NestedField(FieldDefinition field) =>
        field.Type != FieldType.Foreign || _includeForeign
            ? field
            : field with { Eq = Literal.Null, Default = Literal.Null, Required = false };

    private static FieldDefinition ArrayOf(string entity, EntitySchema record) => new()
    {
        Name = entity,
        Type = FieldType.Array,
        Elements = new FieldDefinition { Type = FieldType.Record, Fields = record.Fields, RecordSchema = record },
    };

    private EntitySchema Entity(string name) =>
        _registry.Get(name) ?? throw new InvalidOperationException($"unknown entity: {name}");

    private List<string> ChildrenOf(string entity)
    {
        if (!_children.TryGetValue(entity, out var children))
        {
            children = [];
            _children[entity] = children;
        }

        return children;
    }
}

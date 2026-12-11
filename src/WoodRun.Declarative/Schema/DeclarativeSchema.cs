using WoodRun.Schema;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Declarative.Schema;

internal sealed class DeclarativeSchema
{
    public const string FormatVersionField = "_format_version";
    public const string TransformField = "_transform";
    public const string WorkspaceField = "_workspace";
    public const string DefaultWorkspaceName = "default";
    public const string MetaPrefix = "_";

    private const string TagsEntity = "tags";

    private static readonly IReadOnlyList<Literal> _formatVersions = ["1.1", "2.1", "3.0"];

    private DeclarativeSchema(SchemaRegistry entities, IReadOnlyList<string> knownEntities, EntitySchema schema)
    {
        Entities = entities;
        KnownEntities = knownEntities;
        Schema = schema;
        Relations = new EntityRelations(knownEntities, Entity);
    }

    public SchemaRegistry Entities { get; }

    public IReadOnlyList<string> KnownEntities { get; }

    public EntitySchema Schema { get; }

    public EntityRelations Relations { get; }

    public static DeclarativeSchema Build(SchemaRegistry entities, bool includeForeign)
    {
        var knownEntities = SortedEntityNames(entities);
        var records = new DeclarativeRecords(entities, knownEntities, includeForeign);
        var fields = MetaFields().Concat(knownEntities.Select(records.TopLevelArray));
        var schema = EntitySchema.Create(new SchemaDefinition { Fields = [.. fields] }, entities);
        return new DeclarativeSchema(entities, knownEntities, schema);
    }

    public EntitySchema Entity(string name) =>
        Entities.Get(name) ?? throw new InvalidOperationException($"unknown entity: {name}");

    private static IReadOnlyList<string> SortedEntityNames(SchemaRegistry entities)
    {
        var schemas = EntitySchemas.CoreEntityNames
            .Where(static name => name != TagsEntity)
            .Concat(entities.PluginEntityNames)
            .Select(entities.Get)
            .OfType<EntitySchema>()
            .ToList();
        var (sorted, error) = SchemaTopologicalSort.Sort(schemas);
        if (sorted is null)
        {
            throw new InvalidOperationException(error);
        }

        return [.. sorted.Select(static schema => schema.Name!)];
    }

    private static IEnumerable<FieldDefinition> MetaFields() =>
    [
        new FieldDefinition { Name = FormatVersionField, Type = FieldType.String, Required = true, OneOf = _formatVersions },
        new FieldDefinition { Name = TransformField, Type = FieldType.Boolean, Default = true },
        .. DeclarativeRecords.ExtraAttributes,
        CommonTypedefs.Name with { Name = WorkspaceField, Default = DefaultWorkspaceName },
    ];
}

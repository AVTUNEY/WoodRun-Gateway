using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema;

public sealed class EntitySchema
{
    private readonly Dictionary<string, EntitySchema> _subschemas = new(StringComparer.Ordinal);

    private EntitySchema(SchemaDefinition definition, SchemaRegistry registry)
    {
        Definition = definition;
        Registry = registry;
        Fields = definition.Fields ?? [];
        FieldsByName = Fields
            .GroupBy(static field => field.Name, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Last(), StringComparer.Ordinal);
    }

    public SchemaDefinition Definition { get; }

    public SchemaRegistry Registry { get; }

    public string? Name => Definition.Name;

    public IReadOnlyList<FieldDefinition> Fields { get; }

    public IReadOnlyDictionary<string, FieldDefinition> FieldsByName { get; }

    public IReadOnlyList<string> PrimaryKey => Definition.PrimaryKey;

    public string? SubschemaKey => Definition.SubschemaKey;

    public IReadOnlyDictionary<string, EntitySchema> Subschemas => _subschemas;

    internal IReadOnlyList<EntityCheck> EntityChecks => Definition.EntityChecks ?? [];

    internal IReadOnlyList<ShorthandField> ShorthandFields => Definition.ShorthandFields ?? [];

    internal IReadOnlyList<Transformation> Transformations => Definition.Transformations ?? [];

    public static SchemaBuildResult TryCreate(SchemaDefinition definition, SchemaRegistry? registry = null) =>
        Build(definition, registry ?? new SchemaRegistry(), isSubschema: false);

    public static EntitySchema Create(SchemaDefinition definition, SchemaRegistry? registry = null)
    {
        var result = TryCreate(definition, registry);
        return result.Schema ?? throw new InvalidOperationException(result.Error);
    }

    public string? NewSubschema(string key, SchemaDefinition definition)
    {
        var result = SubschemaFactory.Create(this, key, definition);
        if (result.Schema is not null)
        {
            _subschemas[key] = result.Schema;
        }

        return result.Error;
    }

    public EntitySchema? GetSubschema(JsonObject input) => SubschemaSelector.Select(this, input);

    public IEnumerable<FieldDefinition> EachField(JsonObject? values = null)
    {
        var subschema = values is null ? null : GetSubschema(values);
        return Fields.Select(field => subschema?.FieldsByName.GetValueOrDefault(field.Name) ?? field);
    }

    public ValidationResult Validate(JsonObject input, bool fullCheck = true, JsonObject? originalInput = null, JsonObject? readBeforeWriteEntity = null) =>
        Validate(input, fullCheck, originalInput, readBeforeWriteEntity, new ValidationRun(Registry, isUpdate: false));

    public ValidationResult ValidateInsert(JsonObject input, JsonObject? originalInput = null) =>
        Validate(input, fullCheck: true, originalInput);

    public ValidationResult ValidateUpsert(JsonObject input, JsonObject? originalInput = null) =>
        Validate(input, fullCheck: true, originalInput);

    public ValidationResult ValidateUpdate(JsonObject input, JsonObject? originalInput = null, JsonObject? readBeforeWriteEntity = null) =>
        Validate(input, fullCheck: false, originalInput, readBeforeWriteEntity, new ValidationRun(Registry, isUpdate: true));

    public ValidationResult ValidatePrimaryKey(JsonObject primaryKey, bool ignoreOthers = false) =>
        PrimaryKeyValidator.Validate(this, primaryKey, ignoreOthers, new ValidationRun(Registry, isUpdate: false));

    public ErrorValue? ValidateField(FieldDefinition field, JsonNode? value) =>
        new FieldValidator(new ValidationRun(Registry, isUpdate: false)).Validate(field, value);

    public ValidationResult ValidateImmutableFields(JsonObject input, JsonObject entity) =>
        ImmutableFieldsValidator.Validate(this, input, entity);

    public ProcessResult ProcessAutoFields(JsonObject data, ProcessContext context, ProcessOptions? options = null) =>
        AutoFieldProcessor.Process(this, data, context, options ?? ProcessOptions.Default);

    public JsonObject MergeValues(JsonObject top, JsonObject? bottom) => ValueMerger.Merge(this, top, bottom);

    public bool HasTransformations(JsonObject input) =>
        Transformations.Count > 0 || GetSubschema(input)?.Transformations.Count > 0;

    public TransformResult Transform(JsonObject input, JsonObject? originalInput = null, ProcessContext context = ProcessContext.Insert) =>
        Transformer.Transform(this, input, originalInput, context);

    public JsonObject ExtractPrimaryKeyValues(JsonObject entity) =>
        new(PrimaryKey.Select(name => KeyValuePair.Create(name, entity[name]?.DeepClone())));

    public IReadOnlyList<SchemaConstraint> GetConstraints() => Registry.GetConstraints(this);

    internal ValidationResult Validate(JsonObject input, bool fullCheck, JsonObject? originalInput, JsonObject? readBeforeWriteEntity, ValidationRun run)
    {
        ArgumentNullException.ThrowIfNull(input);
        return EntityValidator.Validate(this, input, fullCheck, originalInput, readBeforeWriteEntity, run);
    }

    internal static EntitySchema ForRecord(FieldDefinition field, SchemaRegistry registry) =>
        new(new SchemaDefinition
        {
            Fields = field.Fields ?? [],
            EntityChecks = field.EntityChecks,
            ShorthandFields = field.ShorthandFields,
        }, registry);

    internal static SchemaBuildResult Build(SchemaDefinition definition, SchemaRegistry registry, bool isSubschema)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var schema = new EntitySchema(definition, registry);
        var error = SchemaRegistration.Register(schema, isSubschema);
        return error is null ? SchemaBuildResult.Ok(schema) : SchemaBuildResult.Fail(error);
    }
}

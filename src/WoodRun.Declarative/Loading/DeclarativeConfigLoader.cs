using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Declarative.Errors;
using WoodRun.Declarative.Flattening;
using WoodRun.Declarative.Ids;
using WoodRun.Declarative.Lua;
using WoodRun.Declarative.Parsing;
using WoodRun.Declarative.Schema;
using WoodRun.Schema;
using WoodRun.Schema.Entities;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Loading;

public sealed class DeclarativeConfigLoader
{
    public const string DefaultWorkspaceId = "0dc6f45b-8f8d-40d2-a504-473544ee190b";
    public const string IdenticalConfiguration = "configuration is identical";

    private const string WorkspacesEntity = "workspaces";
    private const string NameField = "name";
    private const string IdField = "id";

    private readonly DeclarativeSchema _schema;
    private readonly Lazy<DeclarativeSchema> _fullSchema;
    private readonly EntityIdGenerator _ids = new();
    private readonly ForeignRelationships _relationships;
    private readonly bool _partial;

    public DeclarativeConfigLoader(DeclarativeLoaderOptions? options = null)
    {
        options ??= DeclarativeLoaderOptions.Default;
        Entities = EntitySchemas.Build(options.Schemas);
        _schema = DeclarativeSchema.Build(Entities, includeForeign: false);
        _fullSchema = new Lazy<DeclarativeSchema>(() => DeclarativeSchema.Build(Entities, includeForeign: true));
        _relationships = new ForeignRelationships(_schema);
        _partial = options.Partial;
    }

    public SchemaRegistry Entities { get; }

    public IReadOnlyList<string> KnownEntities => _schema.KnownEntities;

    public EntitySchema Schema => _schema.Schema;

    public static UnserializeResult Unserialize(string contents, string? fileName = null) =>
        DeclarativeParser.Unserialize(contents, fileName);

    public DeclarativeParseResult ParseString(string contents, string? fileName = null, string? oldHash = null)
    {
        var unserialized = Unserialize(contents, fileName);
        if (!unserialized.IsValid)
        {
            return Failure(unserialized.Error!);
        }

        return oldHash is not null && oldHash == unserialized.Hash
            ? Failure(IdenticalConfiguration)
            : ParseTable(unserialized.Config!, unserialized.Hash);
    }

    public DeclarativeParseResult ParseTable(JsonObject config, string? hash = null)
    {
        ArgumentNullException.ThrowIfNull(config);
        RoutePathMigration.Apply(config);
        var flattened = Flatten(config);
        if (flattened.Errors is not null)
        {
            return DeclarativeParseResult.Fail(flattened.Errors, PrettyErrorText.Format(flattened.Errors), config);
        }

        var entities = flattened.Entities!;
        var defaultWorkspace = _partial ? FindDefaultWorkspace(entities) : InsertDefaultWorkspace(entities);
        var configuration = new DeclarativeConfiguration
        {
            Entities = entities.ToDictionary(
                static pair => pair.Key,
                static pair => (IReadOnlyDictionary<string, JsonObject>)pair.Value,
                StringComparer.Ordinal),
            Meta = flattened.Meta!,
            Hash = hash ?? ConfigurationHash.Of(CjsonText.Encode(new JsonArray(EntitiesJson(entities), flattened.Meta!.DeepClone()))),
            DefaultWorkspaceId = defaultWorkspace,
        };
        return DeclarativeParseResult.Ok(configuration, config);
    }

    public DeclarativeError CreateFlattenedError(ErrorTree errors, JsonObject input)
    {
        ArgumentNullException.ThrowIfNull(errors);
        ArgumentNullException.ThrowIfNull(input);
        var leftover = ErrorTrees.Copy(errors);
        var flattened = ErrorFlattener.Flatten(_relationships, input.DeepClone().AsObject(), leftover);
        return DeclarativeError.Flattened(leftover, flattened);
    }

    internal FlattenResult Flatten(JsonObject config) => new DeclarativeFlattener(_schema, _fullSchema, _ids).Flatten(config);

    private static DeclarativeParseResult Failure(string error)
    {
        var errors = new ErrorTree();
        errors.Set(DeclarativeError.ParseErrorKey, error);
        return DeclarativeParseResult.Fail(errors, error, null);
    }

    private static string? FindDefaultWorkspace(OrderedDictionary<string, OrderedDictionary<string, JsonObject>> entities) =>
        entities.TryGetValue(WorkspacesEntity, out var workspaces)
            ? workspaces.Values.Where(static workspace => LuaText.AsString(workspace[NameField]) == DeclarativeSchema.DefaultWorkspaceName)
                .Select(static workspace => LuaText.AsString(workspace[IdField]))
                .FirstOrDefault()
            : null;

    private string InsertDefaultWorkspace(OrderedDictionary<string, OrderedDictionary<string, JsonObject>> entities)
    {
        var id = FindDefaultWorkspace(entities) ?? DefaultWorkspaceId;
        if (!entities.TryGetValue(WorkspacesEntity, out var workspaces))
        {
            workspaces = new OrderedDictionary<string, JsonObject>(StringComparer.Ordinal);
            entities[WorkspacesEntity] = workspaces;
        }

        if (!workspaces.ContainsKey(id))
        {
            var workspace = new JsonObject { [NameField] = DeclarativeSchema.DefaultWorkspaceName, [IdField] = id };
            workspaces[id] = _schema.Entity(WorkspacesEntity).ProcessAutoFields(workspace, ProcessContext.Insert).Data!;
        }

        return id;
    }

    private static JsonObject EntitiesJson(OrderedDictionary<string, OrderedDictionary<string, JsonObject>> entities) =>
        new(entities.Select(static pair => KeyValuePair.Create<string, JsonNode?>(
            pair.Key,
            new JsonObject(pair.Value.Select(static row => KeyValuePair.Create<string, JsonNode?>(row.Key, row.Value.DeepClone()))))));
}

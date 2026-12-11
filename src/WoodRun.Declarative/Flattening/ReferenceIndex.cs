using System.Text.Json.Nodes;
using WoodRun.Declarative.Lua;
using WoodRun.Schema;

namespace WoodRun.Declarative.Flattening;

internal sealed class ReferenceIndex
{
    public const string AnyWorkspace = "*";

    private const string WorkspaceIdField = "ws_id";

    private readonly Dictionary<string, EntityIds> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Dictionary<string, Dictionary<string, JsonObject>>> _byKey = new(StringComparer.Ordinal);

    public IEnumerable<KeyValuePair<string, EntityIds>> EntitiesById => _byId;

    public static string WorkspaceOf(JsonObject item) =>
        item.TryGetPropertyValue(WorkspaceIdField, out var workspace) && workspace is not null
            ? LuaText.ToText(workspace)
            : AnyWorkspace;

    public EntityIds? FindIds(string entity) => _byId.GetValueOrDefault(entity);

    public EntityIds Ids(string entity)
    {
        if (!_byId.TryGetValue(entity, out var ids))
        {
            ids = new EntityIds();
            _byId[entity] = ids;
        }

        return ids;
    }

    public bool AddKey(EntitySchema schema, JsonObject item, string entity, string key)
    {
        var workspace = WorkspaceOf(item);
        var endpointKey = schema.Definition.EndpointKey;
        if (endpointKey is not null && schema.FieldsByName.GetValueOrDefault(endpointKey)?.UniqueAcrossWorkspaces == true)
        {
            workspace = AnyWorkspace;
        }

        var keys = Ensure(Ensure(_byKey, workspace), entity);
        return keys.TryAdd(key, item);
    }

    public JsonObject? Find(string workspace, string key, string entity)
    {
        if (_byKey.TryGetValue(workspace, out var entities)
            && entities.TryGetValue(entity, out var keys)
            && keys.TryGetValue(key, out var byKey))
        {
            return byKey;
        }

        return _byId.TryGetValue(entity, out var ids) ? ids.Find(key) : null;
    }

    private static Dictionary<string, TValue> Ensure<TValue>(Dictionary<string, Dictionary<string, TValue>> map, string key)
    {
        if (!map.TryGetValue(key, out var inner))
        {
            inner = new Dictionary<string, TValue>(StringComparer.Ordinal);
            map[key] = inner;
        }

        return inner;
    }
}

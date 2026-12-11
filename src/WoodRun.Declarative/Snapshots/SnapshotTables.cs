using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Core.Entities;
using WoodRun.Core.Snapshots;
using WoodRun.Declarative.Loading;
using WoodRun.Schema;
using WoodRun.Schema.Vaults;

namespace WoodRun.Declarative.Snapshots;

internal sealed class SnapshotTables(DeclarativeConfiguration configuration, SchemaRegistry entities, VaultResolver vaults, Action<string>? warn)
{
    private readonly HashSet<string> _typed = new(StringComparer.Ordinal);
    private readonly bool _transform = EntityTransformer.IsEnabled(configuration);

    public EntityTable<T> Typed<T>(string name, Func<JsonObject, JsonObject>? prepare = null)
        where T : class
    {
        _typed.Add(name);
        var schema = entities.Get(name);
        var rows = Rows(name).Select(pair =>
        {
            var resolved = Resolve(schema, pair.Value);
            return new EntityRow<T>(pair.Key, EntityJson.ToEntity<T>(prepare is null ? resolved : prepare(resolved)), ToElement(pair.Value));
        });
        return new EntityTable<T>(name, EndpointKey(name), rows);
    }

    public IReadOnlyList<EntityTable<UntypedEntity>> Untyped() =>
    [
        .. configuration.Entities.Keys
            .Where(name => !_typed.Contains(name))
            .Select(name => new EntityTable<UntypedEntity>(name, EndpointKey(name), Rows(name).Select(pair =>
            {
                var json = ToElement(pair.Value);
                var resolved = Resolve(entities.Get(name), pair.Value);
                return new EntityRow<UntypedEntity>(pair.Key, new UntypedEntity(ReferenceEquals(resolved, pair.Value) ? json : ToElement(resolved)), json);
            }))),
    ];

    private IEnumerable<KeyValuePair<string, JsonObject>> Rows(string name)
    {
        var schema = _transform ? entities.Get(name) : null;
        return configuration.EntitiesOf(name).Select(pair =>
            schema is null ? pair : KeyValuePair.Create(pair.Key, EntityTransformer.Apply(schema, pair.Value)));
    }

    private JsonObject Resolve(EntitySchema? schema, JsonObject row) =>
        schema is null ? row : ReferenceResolution.Resolve(schema, row, vaults, warn);

    private string? EndpointKey(string name) => entities.Get(name)?.Definition.EndpointKey;

    private static JsonElement ToElement(JsonObject json) => JsonElement.Parse(json.ToJsonString());
}

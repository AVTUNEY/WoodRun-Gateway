using Npgsql;
using WoodRun.Data.Postgres.Connection;
using WoodRun.Data.Postgres.Entities;
using WoodRun.Schema;

namespace WoodRun.Data.Postgres.Dao;

public sealed class DaoRegistry
{
    private readonly Dictionary<string, EntityDao> _daos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IEntityDao> _entities = new(StringComparer.Ordinal);

    private DaoRegistry(string defaultWorkspaceId, Action<EntityChange>? onChange)
    {
        DefaultWorkspaceId = defaultWorkspaceId;
        OnChange = onChange;
    }

    public string DefaultWorkspaceId { get; }

    public Action<EntityChange>? OnChange { get; }

    public IEntityDao this[string name] => _entities[name];

    public bool Contains(string name) => _entities.ContainsKey(name);

    public IEntityDao Generic(string name) => _daos[name];

    public T Get<T>(string name)
        where T : class, IEntityDao => _entities.GetValueOrDefault(name) as T ?? throw new InvalidOperationException($"No entity DAO of type {typeof(T).Name} for '{name}'.");

    public static async Task<DaoRegistry> CreateAsync(PostgresConnector connector, SchemaRegistry schemas, IEnumerable<string> entities, TimeProvider time, Action<EntityChange>? onChange, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ArgumentNullException.ThrowIfNull(schemas);
        ArgumentNullException.ThrowIfNull(entities);
        var registry = new DaoRegistry(await DefaultWorkspaceAsync(connector, cancellationToken), onChange);
        foreach (var name in entities)
        {
            if (schemas.Get(name) is { } schema)
            {
                registry._daos[name] = new EntityDao(new Strategy.PostgresStrategy(connector, schema, time), registry);
            }
        }

        foreach (var (name, dao) in registry._daos)
        {
            registry._entities[name] = EntityDaos.Decorate(dao, registry._daos, connector);
        }

        return registry;
    }

    private static async Task<string> DefaultWorkspaceAsync(PostgresConnector connector, CancellationToken cancellationToken)
    {
        await using var connection = await connector.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT id FROM workspaces WHERE name = 'default'", connection);
        return await command.ExecuteScalarAsync(cancellationToken) is Guid id ? id.ToString() : "";
    }
}

using WoodRun.Schema;

namespace WoodRun.Admin.Entities;

internal sealed class EntityCatalog
{
    public const string Certificates = "certificates";
    public const string Snis = "snis";
    public const string Targets = "targets";
    public const string Upstreams = "upstreams";
    public const string Consumers = "consumers";

    private readonly Dictionary<string, AdminEntity> _byCollection = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AdminEntity> _byName = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AdminEntity> _byNestedCollection = new(StringComparer.Ordinal);

    public EntityCatalog(SchemaRegistry registry, IEnumerable<string> entityNames)
    {
        ArgumentNullException.ThrowIfNull(registry);
        foreach (var name in entityNames)
        {
            if (registry.Get(name) is not { Definition.GenerateAdminApi: true } schema)
            {
                continue;
            }

            var entity = new AdminEntity(schema);
            _byCollection[entity.CollectionName] = entity;
            _byName[entity.Name] = entity;
            _byNestedCollection[entity.NestedCollectionName] = entity;
        }
    }

    public IEnumerable<AdminEntity> All => _byName.Values;

    public AdminEntity? FindByCollection(string collection) => _byCollection.GetValueOrDefault(collection);

    public AdminEntity? FindByName(string name) => _byName.GetValueOrDefault(name);

    public AdminEntity Get(string name) =>
        _byName.GetValueOrDefault(name) ?? throw new InvalidOperationException($"Unknown entity '{name}'.");

    public NestedRelation? FindNested(AdminEntity parent, string collection)
    {
        if (_byNestedCollection.GetValueOrDefault(collection) is not { } child || child.FindForeignFieldTo(parent.Name) is not { } field)
        {
            return null;
        }

        return new NestedRelation(parent, child, field.Name);
    }

    public NestedRelation? FindForeign(AdminEntity child, string fieldName)
    {
        if (child.FindForeignField(fieldName) is not { Reference: { } reference } || FindByName(reference) is not { } parent)
        {
            return null;
        }

        return new NestedRelation(parent, child, fieldName);
    }
}

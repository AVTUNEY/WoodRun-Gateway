using System.Collections.Concurrent;
using WoodRun.Core.Ids;

namespace WoodRun.Declarative.Ids;

public sealed class EntityIdGenerator
{
    public const string EntitiesNamespace = "fd02801f-0957-4a15-a55a-c8d9606f30b5";

    private readonly ConcurrentDictionary<string, string> _namespaces = new(StringComparer.Ordinal);

    public string Generate(string entityName, string key)
    {
        ArgumentNullException.ThrowIfNull(entityName);
        ArgumentNullException.ThrowIfNull(key);
        var entityNamespace = _namespaces.GetOrAdd(entityName, static name => UuidV5.Create(EntitiesNamespace, name));
        return UuidV5.Create(entityNamespace, key);
    }
}

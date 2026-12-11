using System.Collections.Frozen;
using System.Text.Json;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;

namespace WoodRun.Pdk.Consumers;

public sealed class CredentialIndex
{
    private readonly FrozenDictionary<string, Credential> _byKey;

    private CredentialIndex(FrozenDictionary<string, Credential> byKey) => _byKey = byKey;

    public static CredentialIndex Build(ConfigSnapshot snapshot, string entity, string keyField)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var table = snapshot.FindTable(entity) as EntityTable<UntypedEntity>;
        var credentials = new Dictionary<string, Credential>(StringComparer.Ordinal);
        foreach (var row in table?.JsonRows ?? [])
        {
            if (Text(row, keyField) is { } key && Text(row, "id") is { } id)
            {
                credentials.TryAdd(key, new Credential(id, ConsumerIdOf(row), row));
            }
        }

        return new CredentialIndex(credentials.ToFrozenDictionary(StringComparer.Ordinal));
    }

    public Credential? Find(string key) => _byKey.GetValueOrDefault(key);

    private static string? ConsumerIdOf(JsonElement row) =>
        row.TryGetProperty("consumer", out var consumer) && consumer.ValueKind == JsonValueKind.Object ? Text(consumer, "id") : null;

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

using System.Collections.Frozen;
using System.Text.Json;
using WoodRun.Core.Snapshots;

namespace WoodRun.Plugins.Auth.Acl;

internal sealed class ConsumerGroups
{
    private readonly FrozenDictionary<string, string[]> _byConsumer;

    private ConsumerGroups(FrozenDictionary<string, string[]> byConsumer) => _byConsumer = byConsumer;

    public static ConsumerGroups Build(ConfigSnapshot snapshot)
    {
        var rows = (snapshot.FindTable(AclsSchema.Name) as EntityTable<UntypedEntity>)?.JsonRows ?? [];
        var grouped = rows
            .Select(static row => (Consumer: ConsumerIdOf(row), Id: Text(row, "id"), Group: Text(row, "group")))
            .Where(static row => row.Consumer is not null && row.Group is not null)
            .GroupBy(static row => row.Consumer!, StringComparer.Ordinal)
            .ToFrozenDictionary(
                static group => group.Key,
                static group => group.OrderBy(static row => row.Id, StringComparer.Ordinal).Select(static row => row.Group!).ToArray(),
                StringComparer.Ordinal);
        return new ConsumerGroups(grouped);
    }

    public string[]? For(string consumerId) => _byConsumer.GetValueOrDefault(consumerId);

    private static string? ConsumerIdOf(JsonElement row) =>
        row.TryGetProperty("consumer", out var consumer) && consumer.ValueKind == JsonValueKind.Object ? Text(consumer, "id") : null;

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}

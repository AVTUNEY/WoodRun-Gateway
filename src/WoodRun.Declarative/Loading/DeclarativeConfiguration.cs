using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Loading;

public sealed class DeclarativeConfiguration
{
    public required IReadOnlyDictionary<string, IReadOnlyDictionary<string, JsonObject>> Entities { get; init; }

    public required JsonObject Meta { get; init; }

    public required string Hash { get; init; }

    public string? DefaultWorkspaceId { get; init; }

    public IReadOnlyDictionary<string, JsonObject> EntitiesOf(string entity) =>
        Entities.TryGetValue(entity, out var rows) ? rows : new Dictionary<string, JsonObject>();
}

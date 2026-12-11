using System.Text.Json;

namespace WoodRun.Core.Snapshots;

public interface IEntityTable
{
    string Name { get; }

    string? EndpointKey { get; }

    int Count { get; }

    IEnumerable<JsonElement> JsonRows { get; }

    JsonElement? FindJsonById(string id);

    JsonElement? FindJsonByEndpointKey(string key);
}

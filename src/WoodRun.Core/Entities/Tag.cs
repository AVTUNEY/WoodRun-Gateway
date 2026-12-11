using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

public sealed record Tag
{
    [JsonPropertyName("tag")]
    public required string Value { get; init; }

    public required string EntityName { get; init; }

    public required string EntityId { get; init; }
}

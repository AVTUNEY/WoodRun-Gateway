using System.Text.Json.Serialization;

namespace WoodRun.Core.Entities;

public sealed record Target
{
    public required string Id { get; init; }

    public double? CreatedAt { get; init; }

    public double? UpdatedAt { get; init; }

    public required EntityReference Upstream { get; init; }

    [JsonPropertyName("target")]
    public required string Address { get; init; }

    public int? Weight { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}

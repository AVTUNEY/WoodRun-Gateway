namespace WoodRun.Core.Entities;

public sealed record Key
{
    public required string Id { get; init; }

    public EntityReference? Set { get; init; }

    public string? Name { get; init; }

    public required string Kid { get; init; }

    public string? Jwk { get; init; }

    public KeyPem? Pem { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }
}

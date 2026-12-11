namespace WoodRun.Core.Entities;

public sealed record CaCertificate
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public required string Cert { get; init; }

    public string? CertDigest { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
}

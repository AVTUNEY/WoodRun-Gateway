namespace WoodRun.Core.Entities;

public sealed record Certificate
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public required string Cert { get; init; }

    public required string Key { get; init; }

    public string? CertAlt { get; init; }

    public string? KeyAlt { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public IReadOnlyList<string>? Snis { get; init; }
}

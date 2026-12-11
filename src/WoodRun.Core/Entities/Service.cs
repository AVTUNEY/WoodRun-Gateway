namespace WoodRun.Core.Entities;

public sealed record Service
{
    public required string Id { get; init; }

    public long? CreatedAt { get; init; }

    public long? UpdatedAt { get; init; }

    public string? Name { get; init; }

    public int? Retries { get; init; }

    public required Protocol Protocol { get; init; }

    public required string Host { get; init; }

    public required int Port { get; init; }

    public string? Path { get; init; }

    public int? ConnectTimeout { get; init; }

    public int? WriteTimeout { get; init; }

    public int? ReadTimeout { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }

    public EntityReference? ClientCertificate { get; init; }

    public bool? TlsVerify { get; init; }

    public int? TlsVerifyDepth { get; init; }

    public IReadOnlyList<string>? CaCertificates { get; init; }

    public required bool Enabled { get; init; }
}

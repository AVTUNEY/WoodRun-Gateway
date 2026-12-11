namespace WoodRun.Core.Entities;

public sealed record KeyPem
{
    public string? PrivateKey { get; init; }

    public string? PublicKey { get; init; }
}

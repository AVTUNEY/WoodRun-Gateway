using System.Security.Cryptography;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.Jwt;

internal sealed record JwtSecret(Credential Credential, string Key, string Algorithm, string? Secret, string? PublicKey)
{
    public RSA? Rsa { get; } = PublicKey is null ? null : JwtKeys.Rsa(PublicKey);

    public ECDsa? Ecdsa { get; } = PublicKey is null ? null : JwtKeys.Ecdsa(PublicKey);

    public byte[]? Ed25519Key { get; } = PublicKey is null ? null : JwtKeys.Ed25519(PublicKey);

    public bool IsSymmetric => Algorithm.StartsWith("HS", StringComparison.Ordinal);
}

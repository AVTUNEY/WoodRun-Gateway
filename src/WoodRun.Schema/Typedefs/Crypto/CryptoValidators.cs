using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Engine;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Typedefs.Crypto;

internal static class CryptoValidators
{
    public const string CertificateDecodeDetail =
        "x509.new: error:688010A:asn1 encoding routines:asn1_item_embed_d2i:nested asn1 error:asn1/tasn_dec.c:375:";

    public const string CertificateReadDetail = "x509.new: could not read certificate";
    public const string KeyReadDetail = "pkey.new:load_key: could not read key";

    private const string InvalidCertificatePrefix = "invalid certificate: ";
    private const string InvalidKeyPrefix = "invalid key: ";
    private const string InvalidJwk = "could not load JWK, likely not a valid key";
    private const string InvalidPublicKey = "could not load public key";
    private const string InvalidPrivateKey = "could not load private key";
    private const string KeysDoNotMatch = "public key does not match private key";
    private const string PublicKeyField = "public_key";
    private const string PrivateKeyField = "private_key";

    public static string? FindCertificateError(string certificate)
    {
        using var loaded = PemCertificateLoader.Load(certificate);
        if (loaded is not null)
        {
            return null;
        }

        var detail = PemCertificateLoader.HasCertificateBlock(certificate) ? CertificateDecodeDetail : CertificateReadDetail;
        return InvalidCertificatePrefix + detail;
    }

    public static string? FindKeyError(string key) =>
        PemKeyLoader.LoadPublicKeyInfo(key, KeyKinds.Any) is null ? InvalidKeyPrefix + KeyReadDetail : null;

    public static string? FindJwkError(string jwk) =>
        VaultReferences.IsReference(jwk) || JwkKeyLoader.CanLoad(jwk) ? null : InvalidJwk;

    public static CheckResult CheckPemKeys(JsonNode value)
    {
        if (value is not JsonObject keys)
        {
            return CheckResult.Ok;
        }

        var publicKey = Text(keys, PublicKeyField);
        var privateKey = Text(keys, PrivateKeyField);
        if (IsReference(privateKey) || IsReference(publicKey))
        {
            return CheckResult.Ok;
        }

        var publicInfo = publicKey is null ? null : PemKeyLoader.LoadPublicKeyInfo(publicKey, KeyKinds.Public);
        if (publicKey is not null && publicInfo is null)
        {
            return CheckResult.Fail(InvalidPublicKey);
        }

        var privateInfo = privateKey is null ? null : PemKeyLoader.LoadPublicKeyInfo(privateKey, KeyKinds.Private);
        if (privateKey is not null && privateInfo is null)
        {
            return CheckResult.Fail(InvalidPrivateKey);
        }

        return publicInfo is not null && privateInfo is not null && !publicInfo.SequenceEqual(privateInfo)
            ? CheckResult.Fail(KeysDoNotMatch)
            : CheckResult.Ok;
    }

    private static bool IsReference(string? text) => text is not null && VaultReferences.IsReference(text);

    private static string? Text(JsonObject keys, string name) =>
        LuaValues.TryGetString(keys[name], out var text) ? text : null;
}

using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Lua;
using WoodRun.Schema.Typedefs;
using WoodRun.Schema.Typedefs.Crypto;

namespace WoodRun.Schema.Entities.Certificates;

internal static class CertificatesDefinition
{
    public const string Name = "certificates";

    private const string KeyMismatch = "certificate does not match key";
    private const string AlternativeKeyMismatch = "alternative certificate does not match key";
    private const string SameKeyType =
        "certificate and alternative certificate need to have different type (e.g. RSA and ECDSA), the provided certificates were both of the same type";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        Workspaceable = true,
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            CryptoTypedefs.Certificate with { Name = "cert", Required = true, Referenceable = true },
            CryptoTypedefs.Key with { Name = "key", Required = true, Referenceable = true, Encrypted = true },
            CryptoTypedefs.Certificate with { Name = "cert_alt", Required = false, Referenceable = true },
            CryptoTypedefs.Key with { Name = "key_alt", Required = false, Referenceable = true, Encrypted = true },
            CommonTypedefs.Tags with { Name = "tags" },
            new FieldDefinition { Name = "snis", Type = FieldType.Array, Elements = NetworkTypedefs.WildcardHost, Required = false, Transient = true },
        ],
        EntityChecks =
        [
            new MutuallyRequiredCheck(["cert_alt", "key_alt"]),
            new CustomEntityCheck(["cert", "key"], CheckKey),
            new CustomEntityCheck(["cert_alt", "key_alt"], CheckAlternativeKey),
            new CustomEntityCheck(["cert", "cert_alt"], CheckDifferentKeyTypes),
        ],
    };

    private static CheckResult CheckKey(JsonObject entity) =>
        Text(entity, "cert") is { } cert && Text(entity, "key") is { } key && !CertificateInspector.MatchesKey(cert, key)
            ? CheckResult.Fail(KeyMismatch)
            : CheckResult.Ok;

    private static CheckResult CheckAlternativeKey(JsonObject entity) =>
        Text(entity, "cert_alt") is { } cert && Text(entity, "key_alt") is { } key && !CertificateInspector.MatchesKey(cert, key)
            ? CheckResult.Fail(AlternativeKeyMismatch)
            : CheckResult.Ok;

    private static CheckResult CheckDifferentKeyTypes(JsonObject entity) =>
        Text(entity, "cert") is { } cert && Text(entity, "cert_alt") is { } alternative
            && CertificateInspector.KeyAlgorithm(cert) == CertificateInspector.KeyAlgorithm(alternative)
            ? CheckResult.Fail(SameKeyType)
            : CheckResult.Ok;

    private static string? Text(JsonObject entity, string name) =>
        LuaValues.TryGetString(entity[name], out var text) ? text : null;
}

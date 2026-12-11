using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Lua;
using WoodRun.Schema.Typedefs;
using WoodRun.Schema.Typedefs.Crypto;

namespace WoodRun.Schema.Entities.CaCertificates;

internal static class CaCertificatesDefinition
{
    public const string Name = "ca_certificates";

    private const string CertificateTag = "-----BEGIN CERTIFICATE-----";
    private const string OneCertificateOnly = "please submit only one certificate at a time";
    private const string Expired = "certificate expired, \"Not After\" time is in the past";
    private const string NotAuthority = "certificate does not appear to be a CA because it is missing the \"CA\" basic constraint";
    private const string DigestFailed = "cannot create digest value of certificate";

    public static SchemaDefinition Create(TimeProvider clock) => new()
    {
        Name = Name,
        PrimaryKey = ["id"],
        Fields =
        [
            CommonTypedefs.Uuid with { Name = "id" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "created_at" },
            CommonTypedefs.AutoTimestampSeconds with { Name = "updated_at" },
            CryptoTypedefs.Certificate with { Name = "cert", Required = true },
            new FieldDefinition { Name = "cert_digest", Type = FieldType.String, Unique = true },
            CommonTypedefs.Tags with { Name = "tags" },
        ],
        Transformations = [new Transformation { Input = ["cert"], OnWrite = Digest }],
        EntityChecks = [new CustomEntityCheck(["cert"], entity => CheckAuthority(entity, clock.GetUtcNow()))],
    };

    private static TransformResult Digest(IReadOnlyList<JsonNode?> arguments)
    {
        var digest = LuaValues.TryGetString(arguments[0], out var cert) ? CertificateInspector.Sha256Digest(cert) : null;
        return digest is null ? TransformResult.Fail(DigestFailed) : TransformResult.Ok(new JsonObject { ["cert_digest"] = digest });
    }

    private static CheckResult CheckAuthority(JsonObject entity, DateTimeOffset now)
    {
        if (!LuaValues.TryGetString(entity["cert"], out var cert))
        {
            return CheckResult.Ok;
        }

        var seen = cert.IndexOf(CertificateTag, StringComparison.Ordinal);
        if (seen >= 0 && cert.IndexOf(CertificateTag, Math.Min(cert.Length, seen + CertificateTag.Length + 1), StringComparison.Ordinal) >= 0)
        {
            return CheckResult.Fail(OneCertificateOnly);
        }

        if (CertificateInspector.IsExpired(cert, now))
        {
            return CheckResult.Fail(Expired);
        }

        return CertificateInspector.IsCertificateAuthority(cert) ? CheckResult.Ok : CheckResult.Fail(NotAuthority);
    }
}

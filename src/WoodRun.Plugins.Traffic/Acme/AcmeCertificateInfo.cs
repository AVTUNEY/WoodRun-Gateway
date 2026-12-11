using System.Globalization;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeCertificateInfo
{
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    public static JsonObject Describe(string cert, TimeProvider time)
    {
        using var certificate = X509Certificate2.CreateFromPem(cert);
        var notBefore = new DateTimeOffset(certificate.NotBefore.ToUniversalTime());
        var notAfter = new DateTimeOffset(certificate.NotAfter.ToUniversalTime());
        var now = time.GetUtcNow().ToUnixTimeSeconds();
        return new JsonObject
        {
            ["digest"] = Hex(Fingerprint(certificate)),
            ["host"] = CommonName(certificate.SubjectName),
            ["issuer_cn"] = CommonName(certificate.IssuerName),
            ["not_before"] = Local(notBefore, time),
            ["not_after"] = Local(notAfter, time),
            ["valid"] = notBefore.ToUnixTimeSeconds() < now && notAfter.ToUnixTimeSeconds() > now,
            ["serial_number"] = Hex(SerialBytes(certificate)),
            ["pubkey_type"] = KeyType(certificate.PublicKey.Oid.Value),
        };
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "CA5350", Justification = "The certificate listing reports the SHA-1 fingerprint, as the reference gateway's /acme/certificates endpoint does; it protects nothing.")]
    private static byte[] Fingerprint(X509Certificate2 certificate) => SHA1.HashData(certificate.RawData);

    private static string? CommonName(X500DistinguishedName name) =>
        name.EnumerateRelativeDistinguishedNames().FirstOrDefault(static part => part.GetSingleElementType().Value == Oids.CommonName)?.GetSingleElementValue();

    private static string Local(DateTimeOffset moment, TimeProvider time) =>
        TimeZoneInfo.ConvertTime(moment, time.LocalTimeZone).ToString(DateFormat, CultureInfo.InvariantCulture);

    private static byte[] SerialBytes(X509Certificate2 certificate)
    {
        var bytes = certificate.SerialNumberBytes.Span;
        var start = 0;
        while (start < bytes.Length - 1 && bytes[start] == 0)
        {
            start++;
        }

        return bytes[start..].ToArray();
    }

    private static string Hex(byte[] bytes) => string.Join(':', bytes.Select(static value => value.ToString("X2", CultureInfo.InvariantCulture)));

    private static string? KeyType(string? oid) => oid switch
    {
        Oids.RsaEncryption => "rsaEncryption",
        Oids.EllipticCurvePublicKey => "id-ecPublicKey",
        _ => oid,
    };
}

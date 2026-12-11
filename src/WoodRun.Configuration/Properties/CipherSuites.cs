using System.Collections.Frozen;

namespace WoodRun.Configuration.Properties;

internal static class CipherSuites
{
    public const string Custom = "custom";
    public const string Old = "old";

    private const string IntermediateCiphers =
        "ECDHE-ECDSA-AES128-GCM-SHA256:ECDHE-RSA-AES128-GCM-SHA256:ECDHE-ECDSA-AES256-GCM-SHA384:"
        + "ECDHE-RSA-AES256-GCM-SHA384:ECDHE-ECDSA-CHACHA20-POLY1305:ECDHE-RSA-CHACHA20-POLY1305:"
        + "DHE-RSA-AES128-GCM-SHA256:DHE-RSA-AES256-GCM-SHA384:DHE-RSA-CHACHA20-POLY1305";

    private const string OldCiphers =
        IntermediateCiphers
        + ":ECDHE-ECDSA-AES128-SHA256:ECDHE-RSA-AES128-SHA256:ECDHE-ECDSA-AES128-SHA:ECDHE-RSA-AES128-SHA:"
        + "ECDHE-ECDSA-AES256-SHA384:ECDHE-RSA-AES256-SHA384:ECDHE-ECDSA-AES256-SHA:ECDHE-RSA-AES256-SHA:"
        + "DHE-RSA-AES128-SHA256:DHE-RSA-AES256-SHA256:AES128-GCM-SHA256:AES256-GCM-SHA384:AES128-SHA256:"
        + "AES256-SHA256:AES128-SHA:AES256-SHA:DES-CBC3-SHA";

    private static readonly FrozenDictionary<string, CipherSuite> _suites = new Dictionary<string, CipherSuite>
    {
        ["modern"] = new("TLSv1.3", null, null, "off"),
        ["intermediate"] = new("TLSv1.2 TLSv1.3", IntermediateCiphers, "ffdhe2048", "off"),
        [Old] = new("TLSv1 TLSv1.1 TLSv1.2 TLSv1.3", OldCiphers, null, "on"),
        ["fips"] = new("TLSv1.2", "TLSv1.2+FIPS:kRSA+FIPS:!eNULL:!aNULL", null, "on"),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static CipherSuite? Find(string? name) =>
        name is not null && _suites.TryGetValue(name, out var suite) ? suite : null;
}

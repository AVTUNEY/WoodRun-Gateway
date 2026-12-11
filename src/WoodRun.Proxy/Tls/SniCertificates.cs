using System.Collections.Frozen;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using WoodRun.Core.Snapshots;

namespace WoodRun.Proxy.Tls;

public sealed partial class SniCertificates
{
    private const string DefaultSni = "*";

    private readonly FrozenDictionary<string, X509Certificate2> _bySni;

    private SniCertificates(FrozenDictionary<string, X509Certificate2> bySni) => _bySni = bySni;

    public static SniCertificates Build(ConfigSnapshot config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var certificates = config.Certificates.Items.ToDictionary(static certificate => certificate.Id, static certificate => Load(certificate.Cert, certificate.Key), StringComparer.Ordinal);
        var bySni = config.Snis.Items
            .Where(sni => certificates.ContainsKey(sni.Certificate.Id))
            .ToFrozenDictionary(static sni => sni.Name, sni => certificates[sni.Certificate.Id], StringComparer.Ordinal);
        return new SniCertificates(bySni);
    }

    public X509Certificate2? Find(string? serverName)
    {
        if (string.IsNullOrEmpty(serverName))
        {
            return null;
        }

        foreach (var candidate in Candidates(serverName))
        {
            if (candidate is not null && _bySni.TryGetValue(candidate, out var certificate))
            {
                return certificate;
            }
        }

        return null;
    }

    public static X509Certificate2 Load(string certificatePem, string keyPem)
    {
        using var ephemeral = X509Certificate2.CreateFromPem(certificatePem, keyPem);
        return X509CertificateLoader.LoadPkcs12(ephemeral.Export(X509ContentType.Pkcs12), null);
    }

    private static IEnumerable<string?> Candidates(string serverName)
    {
        yield return serverName;
        var wildcard = serverName.IndexOf('*', StringComparison.Ordinal);
        yield return wildcard == 0 ? serverName : wildcard < 0 && PrefixPattern().Match(serverName) is { Success: true } prefix ? "*" + prefix.Groups[2].Value + serverName[prefix.Length..] : null;
        yield return wildcard == serverName.Length - 1 ? serverName : wildcard < 0 && SuffixPattern().Match(serverName) is { Success: true } suffix ? serverName[..suffix.Index] + suffix.Groups[1].Value + "*" : null;
        yield return DefaultSni;
    }

    [GeneratedRegex(@"\G([^.]+)(\.[^.]+\.[^\t\n\v\f\r ]+)", RegexOptions.CultureInvariant)]
    private static partial Regex PrefixPattern();

    [GeneratedRegex(@"([^.]+\.)([^.]+)$", RegexOptions.CultureInvariant)]
    private static partial Regex SuffixPattern();
}

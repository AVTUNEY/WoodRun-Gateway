using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.Acme;

internal static partial class AcmeChain
{
    private const string Header = "-----BEGIN CERTIFICATE-----";
    private const string Footer = "-----END CERTIFICATE-----";

    public static (bool Matches, string? Error) CheckRootIssuer(string chain, string issuerName)
    {
        var start = chain.LastIndexOf(Header, StringComparison.Ordinal);
        var end = start < 0 ? -1 : chain.IndexOf(Footer, start, StringComparison.Ordinal);
        if (end < 0)
        {
            return (false, "cert not found in PEM chain");
        }

        try
        {
            using var certificate = X509Certificate2.CreateFromPem(chain.AsSpan(start, end + Footer.Length - start));
            var commonName = certificate.IssuerName.EnumerateRelativeDistinguishedNames()
                .FirstOrDefault(static name => name.GetSingleElementType().Value == Oids.CommonName)?.GetSingleElementValue();
            if (commonName is null)
            {
                return (false, "cert not found in PEM chain");
            }

            return commonName == issuerName ? (true, null) : (false, "current chain root issuer common name is \"" + commonName + "\"");
        }
        catch (CryptographicException exception)
        {
            return (false, exception.Message);
        }
    }

    public static string? AlternateLink(IReadOnlyList<string> links)
    {
        foreach (var link in links)
        {
            if (AlternatePattern().Match(link) is { Success: true } match)
            {
                return match.Groups[1].Value;
            }
        }

        return null;
    }

    [GeneratedRegex("<(.+)>;\\s*rel=\"alternate\"", RegexOptions.CultureInvariant)]
    private static partial Regex AlternatePattern();
}

using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Traffic.Acme;

internal static partial class AcmeEab
{
    private const string ZeroSslModule = "zerossl-com";
    private const string ZeroSslApi = "https://api.zerossl.com/acme/eab-credentials-email";

    public static Func<string?, CancellationToken, Task<(string? Kid, string? HmacKey, string? Error)>>? ForWebsite(string website, AcmeHttp http)
    {
        var module = WebsitePattern().Replace(website, "$1").Replace('.', '-');
        return module == ZeroSslModule ? (email, cancellationToken) => ZeroSslAsync(http, email, cancellationToken) : null;
    }

    private static async Task<(string? Kid, string? HmacKey, string? Error)> ZeroSslAsync(AcmeHttp http, string? email, CancellationToken cancellationToken)
    {
        var body = "email=" + Uri.EscapeDataString(email ?? "");
        var (reply, error) = await http.SendAsync(HttpMethod.Post, ZeroSslApi, body, [new("Content-Type", "application/x-www-form-urlencoded")], cancellationToken);
        if (reply is null)
        {
            return (null, null, error);
        }

        var decoded = AcmeJson.TryParse(reply.Body);
        if (AcmeJson.IsFalsy(AcmeJson.Field(decoded, "success")))
        {
            return (null, null, "zerossl.com API error: " + reply.Body);
        }

        return AcmeJson.Text(decoded, "eab_kid") is { } kid && AcmeJson.Text(decoded, "eab_hmac_key") is { } key
            ? (kid, key, null)
            : (null, null, "zerossl.com API response missing eab_kid or eab_hmac_key: " + reply.Body);
    }

    [GeneratedRegex("^https?://([^/]+).*$", RegexOptions.CultureInvariant)]
    private static partial Regex WebsitePattern();
}

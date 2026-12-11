using System.Text;
using System.Text.RegularExpressions;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed partial record OAuth2ClientCredentials(string? ClientId, string? ClientSecret, bool FromAuthorizationHeader)
{
    public bool HasNonStringSecret { get; private init; }

    public bool HasSecret => HasNonStringSecret || OAuth2LuaText.Strip(ClientSecret).Length > 0;

    private const string ClientIdParameter = "client_id";
    private const string ClientSecretParameter = "client_secret";

    public static OAuth2ClientCredentials Retrieve(PluginContext context, OAuth2Parameters parameters, OAuth2Config config)
    {
        var header = context.Request.GetHeader(config.AuthHeaderName!);
        if (parameters.IsTruthy(ClientIdParameter) && parameters.IsTruthy(ClientSecretParameter))
        {
            return new OAuth2ClientCredentials(parameters.Text(ClientIdParameter), parameters.Text(ClientSecretParameter), false)
            {
                HasNonStringSecret = !parameters.IsString(ClientSecretParameter),
            };
        }

        if (header is not null)
        {
            return FromHeader(header);
        }

        return new OAuth2ClientCredentials(parameters.IsTruthy(ClientIdParameter) ? parameters.Text(ClientIdParameter) : null, null, false);
    }

    private static OAuth2ClientCredentials FromHeader(string header)
    {
        if (BasicPrefix().Match(header) is not { Success: true } match || OAuth2Base64.Decode(match.Groups[1].Value) is not { } decoded)
        {
            return new OAuth2ClientCredentials(null, null, true);
        }

        var text = Encoding.UTF8.GetString(decoded);
        var colon = text.IndexOf(':', StringComparison.Ordinal);
        return colon < 0
            ? new OAuth2ClientCredentials(text, null, true)
            : new OAuth2ClientCredentials(text[..colon], text[(colon + 1)..], true);
    }

    [GeneratedRegex(@"\s*[Bb]asic\s*(.+)", RegexOptions.CultureInvariant)]
    private static partial Regex BasicPrefix();
}

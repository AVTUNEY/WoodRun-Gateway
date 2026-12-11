using WoodRun.Core.Tools;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed class OAuth2AuthorizeRequest(OAuth2Parameters parameters)
{
    public OAuth2Parameters Parameters { get; } = parameters;

    public OAuth2Reply Reply { get; } = new();

    public OAuth2Client? Client { get; set; }

    public string? RedirectUri { get; set; }

    public ParsedUrl? ParsedRedirectUri { get; set; }

    public bool IsImplicitGrant { get; set; }
}

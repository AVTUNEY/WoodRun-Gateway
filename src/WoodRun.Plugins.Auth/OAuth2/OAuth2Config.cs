namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2Config
{
    public IReadOnlyList<string>? Scopes { get; init; }

    public bool MandatoryScope { get; init; }

    public string? ProvisionKey { get; init; }

    public double TokenExpiration { get; init; } = 7200;

    public bool EnableAuthorizationCode { get; init; }

    public bool EnableImplicitGrant { get; init; }

    public bool EnableClientCredentials { get; init; }

    public bool EnablePasswordGrant { get; init; }

    public bool HideCredentials { get; init; }

    public bool AcceptHttpIfAlreadyTerminated { get; init; }

    public string? Anonymous { get; init; }

    public bool GlobalCredentials { get; init; }

    public string? AuthHeaderName { get; init; } = "authorization";

    public double RefreshTokenTtl { get; init; } = 1209600;

    public bool ReuseRefreshToken { get; init; }

    public string? Pkce { get; init; } = "lax";

    public string? Realm { get; init; }
}

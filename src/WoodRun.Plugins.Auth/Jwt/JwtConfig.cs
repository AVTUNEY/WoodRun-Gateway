namespace WoodRun.Plugins.Auth.Jwt;

internal sealed record JwtConfig
{
    public IReadOnlyList<string> UriParamNames { get; init; } = ["jwt"];

    public IReadOnlyList<string> CookieNames { get; init; } = [];

    public string? KeyClaimName { get; init; } = "iss";

    public bool SecretIsBase64 { get; init; }

    public IReadOnlyList<string>? ClaimsToVerify { get; init; }

    public string? Anonymous { get; init; }

    public bool RunOnPreflight { get; init; } = true;

    public double? MaximumExpiration { get; init; }

    public IReadOnlyList<string> HeaderNames { get; init; } = ["authorization"];

    public string? Realm { get; init; }
}

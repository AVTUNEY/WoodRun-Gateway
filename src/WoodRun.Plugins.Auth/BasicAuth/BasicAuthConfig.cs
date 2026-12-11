namespace WoodRun.Plugins.Auth.BasicAuth;

internal sealed record BasicAuthConfig
{
    public string? Anonymous { get; init; }

    public bool HideCredentials { get; init; }

    public string Realm { get; init; } = "service";
}

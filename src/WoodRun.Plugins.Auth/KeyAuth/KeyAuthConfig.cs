namespace WoodRun.Plugins.Auth.KeyAuth;

internal sealed record KeyAuthConfig
{
    public IReadOnlyList<string> KeyNames { get; init; } = ["apikey"];

    public bool HideCredentials { get; init; }

    public string? Anonymous { get; init; }

    public bool KeyInHeader { get; init; } = true;

    public bool KeyInQuery { get; init; } = true;

    public bool KeyInBody { get; init; }

    public bool RunOnPreflight { get; init; } = true;

    public string? Realm { get; init; }
}

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Exit
{
    public static IReadOnlyList<KeyValuePair<string, string>> NoStoreHeaders { get; } =
    [
        new("cache-control", "no-store"),
        new("pragma", "no-cache"),
    ];
}

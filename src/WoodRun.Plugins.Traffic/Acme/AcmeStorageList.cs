namespace WoodRun.Plugins.Traffic.Acme;

internal readonly record struct AcmeStorageList(IReadOnlyList<string> Keys, string? Error)
{
    public static AcmeStorageList Of(IReadOnlyList<string> keys) => new(keys, null);

    public static AcmeStorageList Failed(string? error) => new([], error);
}

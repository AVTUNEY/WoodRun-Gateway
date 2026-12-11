namespace WoodRun.Plugins.Traffic.Acme;

internal readonly record struct AcmeStorageRead(string? Value, string? Error)
{
    public static AcmeStorageRead Missing { get; } = new(null, null);

    public static AcmeStorageRead Found(string? value) => new(value, null);

    public static AcmeStorageRead Failed(string error) => new(null, error);
}

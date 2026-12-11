namespace WoodRun.Plugins.Traffic.Acme;

internal readonly record struct AcmeCached<T>(T? Value, string? Error)
    where T : class
{
    public static AcmeCached<T> Missing { get; } = new(null, null);

    public static AcmeCached<T> Failed(string error) => new(null, error);
}

namespace WoodRun.Plugins.Observability.Tests.Support;

public sealed class ZipkinIntegrationFixture : IAsyncDisposable
{
    public const string OldPropagation = "old";
    public const string NewPropagation = "new";

    private readonly Dictionary<string, Task<ZipkinIntegration>> _started = new(StringComparer.Ordinal);

    public static TheoryData<int, string> Variants => new()
    {
        { 8, OldPropagation },
        { 8, NewPropagation },
        { 16, OldPropagation },
        { 16, NewPropagation },
    };

    internal Task<ZipkinIntegration> StartAsync(int byteCount, string propagation)
    {
        var key = string.Concat(propagation, ":", byteCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!_started.TryGetValue(key, out var integration))
        {
            integration = ZipkinIntegration.StartAsync(propagation == NewPropagation, byteCount);
            _started[key] = integration;
        }

        return integration;
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var integration in _started.Values)
        {
            await (await integration).DisposeAsync();
        }
    }
}

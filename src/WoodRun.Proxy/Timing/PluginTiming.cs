namespace WoodRun.Proxy.Timing;

internal readonly struct PluginTiming : IDisposable
{
    private readonly RequestTiming _timing;

    private readonly AsyncLocal<Pdk.Timing.PluginOperations?>? _active;
    private readonly Pdk.Timing.PluginOperations? _previous;

    public PluginTiming(RequestTiming timing, string name, string id, AsyncLocal<Pdk.Timing.PluginOperations?>? active)
    {
        _timing = timing;
        timing.Enter(name);
        timing.Enter(id);
        _active = active;
        _previous = active?.Value;
        active?.Value = new Pdk.Timing.PluginOperations(active);
    }

    public void Dispose()
    {
        if (_active?.Value is { } operations)
        {
            _active.Value = _previous;
            operations.Dispose();
            var finished = operations.Finish();
            while (finished.TryDequeue(out var result))
            {
                _timing.AddOperation(result);
            }
        }

        _timing.Leave();
        _timing.Leave();
    }
}

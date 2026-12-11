namespace WoodRun.Proxy.Timing;

internal readonly struct TimingScope : IDisposable
{
    private readonly RequestTiming _timing;

    public TimingScope(RequestTiming timing, string name)
    {
        _timing = timing;
        timing.Enter(name);
    }

    public void Dispose() => _timing.Leave();
}

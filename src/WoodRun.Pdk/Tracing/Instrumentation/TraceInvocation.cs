namespace WoodRun.Pdk.Tracing.Instrumentation;

public sealed class TraceInvocation : IDisposable
{
    private readonly AsyncLocal<TraceInvocation?>? _current;
    private readonly TraceInvocation? _previous;
    private readonly GatewaySpan? _phase;

    internal TraceInvocation(RequestSpans request, GatewaySpan? phase, AsyncLocal<TraceInvocation?>? current)
    {
        Request = request;
        _phase = phase;
        _current = current;
        _previous = current?.Value;
        current?.Value = this;
    }

    internal RequestSpans Request { get; }

    internal byte[] ParentId => _phase?.Id ?? Request.Root.Id;

    internal bool Finished => Volatile.Read(ref _finished) != 0;
    private int _finished;

    public void Dispose()
    {
        Interlocked.Exchange(ref _finished, 1);
        _current?.Value = _previous;
        _phase?.Dispose();
    }
}

using System.Diagnostics;
using WoodRun.Pdk.Logging;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Plugins;

internal sealed class TryRecorder(TimeProvider time)
{
    private const string Failed = "failed";
    private const string Next = "next";

    private readonly List<UpstreamTry> _tries = [];
    private readonly List<int> _statuses = [];

    public IReadOnlyList<UpstreamTry> Tries => _tries;

    public string UpstreamUri { get; private set; } = "";

    public bool Prepared { get; private set; }

    public string Statuses => string.Join(", ", _statuses);

    public void Start(UpstreamTarget target, long selectedAt)
    {
        if (target.Endpoint is not { } endpoint)
        {
            return;
        }

        var latency = (long)Stopwatch.GetElapsedTime(selectedAt).TotalMilliseconds;
        _tries.Add(new UpstreamTry(endpoint.Address.ToString(), endpoint.Port, time.GetUtcNow().ToUnixTimeMilliseconds() - latency, latency) { Hostname = target.Hostname });
    }

    public void Prepare() => Prepared = true;

    public void Forwarding(string upstreamUri) => UpstreamUri = upstreamUri;

    public void Answered(int status) => _statuses.Add(status);

    public void Fail(int status, bool retried)
    {
        _statuses.Add(status);
        if (_tries.Count > 0)
        {
            _tries[^1] = _tries[^1] with { State = retried ? Next : Failed, Code = status };
        }
    }
}

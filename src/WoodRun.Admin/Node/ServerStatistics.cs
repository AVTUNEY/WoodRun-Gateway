using System.Text.Json.Nodes;

namespace WoodRun.Admin.Node;

internal sealed class ServerStatistics
{
    private long _accepted;
    private long _active;
    private long _requests;
    private long _writing;

    public void ConnectionOpened()
    {
        Interlocked.Increment(ref _accepted);
        Interlocked.Increment(ref _active);
    }

    public void ConnectionClosed() => Interlocked.Decrement(ref _active);

    public void RequestStarted()
    {
        Interlocked.Increment(ref _requests);
        Interlocked.Increment(ref _writing);
    }

    public void RequestFinished() => Interlocked.Decrement(ref _writing);

    public IReadOnlyDictionary<string, long> Counters()
    {
        var accepted = Interlocked.Read(ref _accepted);
        var active = Interlocked.Read(ref _active);
        var writing = Interlocked.Read(ref _writing);
        return new Dictionary<string, long>(StringComparer.Ordinal)
        {
            ["accepted"] = accepted,
            ["handled"] = accepted,
            ["total"] = Interlocked.Read(ref _requests),
            ["active"] = active,
            ["reading"] = 0,
            ["writing"] = writing,
            ["waiting"] = Math.Max(0, active - writing),
        };
    }

    public JsonObject ToJson()
    {
        var accepted = Interlocked.Read(ref _accepted);
        var active = Interlocked.Read(ref _active);
        var writing = Interlocked.Read(ref _writing);
        return new JsonObject
        {
            ["connections_active"] = active,
            ["connections_reading"] = 0,
            ["connections_writing"] = writing,
            ["connections_waiting"] = Math.Max(0, active - writing),
            ["connections_accepted"] = accepted,
            ["connections_handled"] = accepted,
            ["total_requests"] = Interlocked.Read(ref _requests),
        };
    }
}

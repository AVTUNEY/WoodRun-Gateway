using System.Diagnostics;
using System.Text.Json;

namespace WoodRun.Proxy.Timing;

internal sealed class TimingNode
{
    private Dictionary<string, TimingNode>? _children;
    private long _started;
    private double? _elapsed;

    public string? ServerName { get; set; }

    public bool? CacheHit { get; set; }

    public double Milliseconds => Math.Floor((_elapsed ?? 0) * 100) / 100;

    public TimingNode Child(string name)
    {
        _children ??= new(StringComparer.Ordinal);
        if (!_children.TryGetValue(name, out var child))
        {
            child = new TimingNode();
            _children.Add(name, child);
        }

        return child;
    }

    public void Add(TimeSpan elapsed) => _elapsed = (_elapsed ?? 0) + elapsed.TotalMilliseconds;

    public void Start() => _started = Stopwatch.GetTimestamp();

    public void Stop()
    {
        _elapsed = (_elapsed ?? 0) + Stopwatch.GetElapsedTime(_started).TotalMilliseconds;
        _started = 0;
    }

    public void SetDuration(long milliseconds) => _elapsed = milliseconds;

    public double GatewayTime()
    {
        var total = 0d;
        if (_children is not null)
        {
            foreach (var (name, child) in _children)
            {
                if (name != "upstream")
                {
                    total += child.Milliseconds;
                }
            }
        }

        return total;
    }

    public void Write(Utf8JsonWriter writer)
    {
        if (_started != 0)
        {
            var now = TimeProvider.System.GetUtcNow();
            var start = now - Stopwatch.GetElapsedTime(_started);
            writer.WriteNumber("____start____", (start.UtcTicks - DateTimeOffset.UnixEpoch.UtcTicks) * 100);
        }

        if (_elapsed.HasValue)
        {
            writer.WriteNumber("total_time", Milliseconds);
        }

        if (ServerName is { } host)
        {
            writer.WriteBoolean("attempt_reuse_session", false);
            writer.WriteString("sni", host);
        }

        if (CacheHit is { } cached)
        {
            writer.WriteBoolean("cache_hit", cached);
        }

        if (_children is null)
        {
            return;
        }

        writer.WriteStartObject("child");
        foreach (var (name, child) in _children)
        {
            writer.WriteStartObject(name);
            child.Write(writer);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }
}

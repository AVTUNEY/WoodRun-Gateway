using System.Buffers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Timing;

internal sealed class RequestTiming(string requestId, bool loopback, bool log, AsyncLocal<Pdk.Timing.PluginOperations?>? activeOperations)
{
    private const int HeaderLimit = 2048;
    private const int LogLimit = 3072;
    private const string TruncatedMessage = "Output is truncated, please check the error_log for full output by filtering with the request_id.";
    private readonly TimingNode _root = new();
    private readonly Stack<TimingNode> _parents = new();
    private TimingNode? _current;
    private bool _log = log;

    private bool _inAccess;
    private bool _buffered;
    private bool _headerClosed;

    public void BeginAccess()
    {
        _inAccess = true;
        Enter("access");
    }

    public void FinishAccess()
    {
        if (_inAccess && WorkspaceId is not null)
        {
            _inAccess = false;
            Leave();
        }
    }

    public void BeginBalance(bool buffered)
    {
        FinishAccess();
        if (buffered && !_buffered)
        {
            _buffered = true;
            Enter("response");
        }

        Enter("balancer");
    }

    public void BeginHeaders()
    {
        FinishAccess();
        Enter("header_filter");
    }

    public void BufferedPluginPhase(bool buffered)
    {
        if (buffered && _buffered)
        {
            _headerClosed = true;
            Leave();
        }
    }

    public void FinishHeaders(ProxyExchange exchange)
    {
        if (!_headerClosed)
        {
            Leave();
        }

        if (_buffered)
        {
            Leave();
        }

        _headerClosed = false;
        _buffered = false;
        WriteHeader(exchange);
    }

    public TimingScope Measure(string name) => new(this, name);

    public string? WorkspaceId { get; set; }

    public void Enter(string name)
    {
        var parent = _current ?? _root;
        _parents.Push(parent);
        _current = parent.Child(name);
        _current.Start();
    }

    public void Leave()
    {
        _current!.Stop();
        _current = _parents.Pop();
    }

    public TimingScope? PluginGroup(int count) => count == 0 ? null : new TimingScope(this, "plugins");

    public PluginTiming Plugin(string name, string id) => new(this, name, id, activeOperations);

    public void AddOperation(Pdk.Timing.NetworkMeasurement measurement)
    {
        var peer = measurement.Peer;
        var node = _current!;
        if (peer.Group is { } name)
        {
            node = node.Child(name);
            if (measurement.Operation is null)
            {
                node.Add(measurement.Elapsed);
            }
        }

        if (peer.Authority is { } authority)
        {
            node = node.Child(authority);
            if (measurement.Operation is null)
            {
                node.Add(measurement.Elapsed);
            }
        }

        if (measurement.Operation == "http_request")
        {
            node.Child("http_request").Add(measurement.Elapsed);
        }
        else if (measurement.Operation is { } operation)
        {
            node = node.Child("connections");
            node.Add(measurement.Elapsed);
            node = node.Child(peer.Destination);
            node.Add(measurement.Elapsed);
            var leaf = node.Child(operation);
            leaf.Add(measurement.Elapsed);
            leaf.ServerName = measurement.ServerName;
        }
    }

    public void CacheLookup(bool hit) => _current!.CacheHit = hit;

    public void WriteHeader(ProxyExchange exchange)
    {
        Upstream(exchange, null);
        var output = Serialize();
        if (!loopback && output.WrittenCount >= HeaderLimit)
        {
            output = Serialize(truncate: true);
            _log = true;
        }

        exchange.Context.Response.Headers[RequestDebugHeaders.Output] = Encoding.UTF8.GetString(output.WrittenSpan);
    }

    public void WriteLog(ProxyExchange exchange, ILogger logger, long completedAt)
    {
        if (!_log || !logger.IsEnabled(LogLevel.Information))
        {
            return;
        }

        Upstream(exchange, completedAt);
        var output = Serialize().WrittenSpan;
        if (output.Length < LogLimit)
        {
            var text = Encoding.UTF8.GetString(output);
            RequestDebugLog.Output(logger, requestId, text);
            return;
        }

        var parts = (output.Length + LogLimit - 1) / LogLimit;
        for (var index = 0; index < parts; index++)
        {
            var offset = index * LogLimit;
            var part = output.Slice(offset, Math.Min(LogLimit, output.Length - offset));
            var text = Encoding.UTF8.GetString(part);
            RequestDebugLog.Part(logger, requestId, index + 1, parts, text);
        }
    }

    private ArrayBufferWriter<byte> Serialize(bool truncate = false)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(buffer);
        writer.WriteStartObject();
        writer.WriteString("request_id", requestId);
        if (truncate)
        {
            writer.WriteBoolean("truncated", true);
            writer.WriteString("message", TruncatedMessage);
        }
        else
        {
            if (WorkspaceId is not null)
            {
                writer.WriteString("workspace_id", WorkspaceId);
            }

            _root.Write(writer);
            writer.WriteNumber("total_time_without_upstream", _root.GatewayTime());
        }

        writer.WriteEndObject();
        writer.Flush();
        return buffer;
    }

    private void Upstream(ProxyExchange exchange, long? completedAt)
    {
        if (exchange is not { Proxied: true, UpstreamStartedAt: { } start, UpstreamHeadersAt: { } headers })
        {
            return;
        }

        var waiting = ProxyExchange.Milliseconds(start, headers);
        var total = ProxyExchange.Milliseconds(start, completedAt ?? headers);
        var upstream = _root.Child("upstream");
        upstream.SetDuration(total);
        upstream.Child("time_to_first_byte").SetDuration(waiting);
        if (completedAt.HasValue)
        {
            upstream.Child("streaming").SetDuration(total - waiting);
        }
    }
}

using System.Collections.Concurrent;
using System.Threading.Channels;

namespace WoodRun.EchoUpstream;

public static class TraceSink
{
    public const string PathPrefix = "/__traces/";
    private static readonly ConcurrentDictionary<string, Channel<EchoRequest>> _sinks = new(StringComparer.Ordinal);

    public static ChannelReader<EchoRequest> Register(string name) => _sinks.GetOrAdd(name, static _ => Channel.CreateUnbounded<EchoRequest>()).Reader;

    public static void Remove(string name) => _sinks.TryRemove(name, out _);

    public static async Task WriteAsync(Stream stream, EchoRequest request, CancellationToken cancellationToken)
    {
        if (_sinks.TryGetValue(request.Target[PathPrefix.Length..], out var channel))
        {
            channel.Writer.TryWrite(request);
        }

        await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Length: 0\r\n\r\n"u8.ToArray(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}

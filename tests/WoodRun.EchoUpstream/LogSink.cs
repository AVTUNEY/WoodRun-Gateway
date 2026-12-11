using System.Collections.Concurrent;
using System.Text;
using System.Threading.Channels;

namespace WoodRun.EchoUpstream;

public static class LogSink
{
    public const string PathPrefix = "/__logsink/";

    private const string CustomHeaderPrefix = "x-";

    private static readonly ConcurrentDictionary<string, Channel<LogEntry>> _entries = new(StringComparer.Ordinal);

    public static bool Accepts(EchoRequest request) => request.Target.StartsWith(PathPrefix, StringComparison.Ordinal);

    public static async Task WriteAsync(Stream stream, EchoRequest request, CancellationToken cancellationToken)
    {
        var name = request.Target[PathPrefix.Length..];
        var headers = request.Headers
            .Where(static header => header.Key.StartsWith(CustomHeaderPrefix, StringComparison.OrdinalIgnoreCase))
            .Select(static header => KeyValuePair.Create(header.Key.ToLowerInvariant(), header.Value))
            .ToList();
        Add(name, new LogEntry(Encoding.UTF8.GetString(request.Body), headers));
        await stream.WriteAsync("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 2\r\n\r\n{}"u8.ToArray(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public static void Add(string name, LogEntry entry) => Queue(name).Writer.TryWrite(entry);

    public static async Task<IReadOnlyList<LogEntry>> TakeAsync(string name, CancellationToken cancellationToken)
    {
        var reader = Queue(name).Reader;
        var first = await reader.ReadAsync(cancellationToken);
        return Drain(reader, [first]);
    }

    public static IReadOnlyList<LogEntry> Take(string name) => Drain(Queue(name).Reader, []);

    private static Channel<LogEntry> Queue(string name) =>
        _entries.GetOrAdd(name, static _ => Channel.CreateUnbounded<LogEntry>());

    private static List<LogEntry> Drain(ChannelReader<LogEntry> reader, List<LogEntry> taken)
    {
        while (reader.TryRead(out var entry))
        {
            taken.Add(entry);
        }

        return taken;
    }
}

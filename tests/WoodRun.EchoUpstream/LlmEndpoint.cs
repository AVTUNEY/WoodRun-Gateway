using System.Text;

namespace WoodRun.EchoUpstream;

public static class LlmEndpoint
{
    public const string PathPrefix = "/__llm/";
    public const string Sink = "llm";
    public const string PathHeader = "x-llm-path";

    private const string JsonExtension = ".json";
    private const string EventStreamExtension = ".sse";
    private const string StatusSeparator = "@";

    private static readonly string[] _recordedHeaders = ["authorization", "api-key", "x-api-key", "anthropic-version", "content-type", "x-goog-api-key", "accept"];

    public static string FixtureDirectory { get; set; } = "";

    public static bool Accepts(EchoRequest request) => request.Target.StartsWith(PathPrefix, StringComparison.Ordinal);

    public static async Task WriteAsync(Stream stream, EchoRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(request);
        var rest = request.Target[PathPrefix.Length..];
        var slash = rest.IndexOf('/', StringComparison.Ordinal);
        var fixture = slash < 0 ? rest : rest[..slash];
        Record(request, slash < 0 ? "/" : rest[slash..]);
        var (status, name) = Status(fixture);
        var path = Path.Combine(FixtureDirectory, name);
        var streaming = File.Exists(path + EventStreamExtension);
        var body = streaming ? await File.ReadAllBytesAsync(path + EventStreamExtension, cancellationToken)
            : File.Exists(path + JsonExtension) ? await File.ReadAllBytesAsync(path + JsonExtension, cancellationToken)
            : Encoding.UTF8.GetBytes("{\"error\":\"unknown fixture " + name + "\"}");
        if (streaming)
        {
            await WriteEventStreamAsync(stream, status, body, cancellationToken);
            return;
        }

        var head = $"HTTP/1.1 {status} OK\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellationToken);
        await stream.WriteAsync(body, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private static async Task WriteEventStreamAsync(Stream stream, int status, byte[] body, CancellationToken cancellationToken)
    {
        var head = $"HTTP/1.1 {status} OK\r\nContent-Type: text/event-stream\r\nTransfer-Encoding: chunked\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(head), cancellationToken);
        foreach (var eventText in Encoding.UTF8.GetString(body).Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var bytes = Encoding.UTF8.GetBytes(eventText + "\n\n");
            await stream.WriteAsync(Encoding.ASCII.GetBytes(bytes.Length.ToString("x", System.Globalization.CultureInfo.InvariantCulture) + "\r\n"), cancellationToken);
            await stream.WriteAsync(bytes, cancellationToken);
            await stream.WriteAsync("\r\n"u8.ToArray(), cancellationToken);
            await stream.FlushAsync(cancellationToken);
        }

        await stream.WriteAsync("0\r\n\r\n"u8.ToArray(), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private static (int Status, string Name) Status(string fixture)
    {
        var separator = fixture.LastIndexOf(StatusSeparator, StringComparison.Ordinal);
        return separator > 0 && int.TryParse(fixture[(separator + 1)..], System.Globalization.CultureInfo.InvariantCulture, out var status)
            ? (status, fixture[..separator])
            : (200, fixture);
    }

    private static void Record(EchoRequest request, string providerPath)
    {
        var headers = request.Headers
            .Where(static header => _recordedHeaders.Contains(header.Key, StringComparer.OrdinalIgnoreCase))
            .Select(static header => KeyValuePair.Create("x-llm-" + header.Key.ToLowerInvariant(), header.Value))
            .Append(KeyValuePair.Create(PathHeader, providerPath))
            .ToList();
        var body = request.Body.Length == 0 ? "{}" : Encoding.UTF8.GetString(request.Body);
        LogSink.Add(Sink, new LogEntry(body, headers));
    }
}

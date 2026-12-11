using System.Net;
using System.Net.Http.Headers;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpExporter(OpenTelemetryConfig config, HttpMessageInvoker? client)
{
    private const string ContentType = "application/x-protobuf";

    public async ValueTask<string?> SendAsync(IReadOnlyList<OtlpEntry> entries, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, config.TracesEndpoint) { Content = new ByteArrayContent(Encode(entries)) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(ContentType);
        foreach (var (name, value) in config.Headers ?? new Dictionary<string, string>())
        {
            if (!request.Headers.TryAddWithoutValidation(name, value))
            {
                request.Content.Headers.Remove(name);
                request.Content.Headers.TryAddWithoutValidation(name, value);
            }
        }

        try
        {
            using var temporary = client is null ? OtlpTransports.Create(config) : null;
            using var response = await (client ?? temporary!).SendAsync(request, cancellationToken);
            return response.StatusCode == HttpStatusCode.OK ? null
                : $"response error: {(int)response.StatusCode}, body: {await response.Content.ReadAsStringAsync(cancellationToken)}";
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or TimeoutException or ObjectDisposedException or System.Net.Sockets.SocketException)
        {
            return "failed to send request: " + exception.Message;
        }
    }

    internal static byte[] Encode(IReadOnlyList<OtlpEntry> entries)
    {
        var scope = new OtlpMessage();
        scope.Text(1, "woodrun-internal");
        scope.Text(2, "0.1.0");
        var request = new OtlpMessage();
        var writer = new OtlpSpan();
        foreach (var group in entries.GroupBy(static entry => entry.Resource))
        {
            var spans = new OtlpMessage();
            spans.Message(1, scope);
            foreach (var entry in group)
            {
                writer.Write(spans, entry.TraceId, entry.Span);
            }

            var resourceSpans = new OtlpMessage();
            resourceSpans.Bytes(1, group.Key);
            resourceSpans.Message(2, spans);
            request.Message(1, resourceSpans);
        }

        return request.Bytes();
    }
}

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace WoodRun.EchoUpstream;

public static class EchoResponseWriter
{
    public const string MarkerHeader = "X-Echo-Upstream";
    public const string StatusControlHeader = "X-Echo-Status";
    public const string ResponseHeaderControlHeader = "X-Echo-Response-Header";
    public const string SampleHeadersControlHeader = "X-Echo-Sample-Headers";
    public const string ContentTypeControlHeader = "X-Echo-Content-Type";

    private static readonly string[] _sampleResponseHeaders =
        ["x-ReSp-MiXeD: 1", "Set-Cookie: a=1", "Set-Cookie: b=2", "X-Resp-Dup: a", "x-resp-dup: b"];

    public static async Task WriteAsync(Stream stream, EchoRequest request, CancellationToken cancellationToken)
    {
        var body = BuildBody(request);
        var head = BuildHead(request, body.Length);
        await stream.WriteAsync(Encoding.Latin1.GetBytes(head), cancellationToken);
        if (request.Method != "HEAD")
        {
            await stream.WriteAsync(body, cancellationToken);
        }

        await stream.FlushAsync(cancellationToken);
    }

    public static byte[] BuildBody(EchoRequest request)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteString("method", request.Method);
            json.WriteString("target", request.Target);
            json.WriteString("version", request.Version);
            json.WriteBoolean("chunked", request.WasChunked);
            json.WriteStartArray("headers");
            foreach (var header in request.Headers)
            {
                json.WriteStartArray();
                json.WriteStringValue(header.Key);
                json.WriteStringValue(header.Value);
                json.WriteEndArray();
            }

            json.WriteEndArray();
            json.WriteNumber("bodyLength", request.Body.Length);
            json.WriteString("body", Encoding.UTF8.GetString(request.Body));
            json.WriteEndObject();
        }

        return buffer.ToArray();
    }

    private static string BuildHead(EchoRequest request, int bodyLength)
    {
        var status = StatusCode(request);
        var head = new StringBuilder()
            .Append(CultureInfo.InvariantCulture, $"HTTP/1.1 {status} {ReasonPhrase(status)}\r\n")
            .Append("Content-Type: ").Append(request.FirstHeader(ContentTypeControlHeader) ?? "application/json").Append("\r\n")
            .Append(CultureInfo.InvariantCulture, $"Content-Length: {bodyLength}\r\n")
            .Append(MarkerHeader).Append(": 1\r\n");

        var sampleHeaders = request.FirstHeader(SampleHeadersControlHeader) is null ? [] : _sampleResponseHeaders;
        foreach (var extra in request.HeaderValues(ResponseHeaderControlHeader).Concat(sampleHeaders))
        {
            head.Append(extra).Append("\r\n");
        }

        head.Append(request.WantsClose() ? "Connection: close\r\n" : "Connection: keep-alive\r\n");
        return head.Append("\r\n").ToString();
    }

    private static int StatusCode(EchoRequest request) =>
        int.TryParse(request.FirstHeader(StatusControlHeader), CultureInfo.InvariantCulture, out var status)
            ? status
            : 200;

    private static string ReasonPhrase(int status) => status switch
    {
        200 => "OK",
        201 => "Created",
        204 => "No Content",
        301 => "Moved Permanently",
        302 => "Found",
        400 => "Bad Request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not Found",
        500 => "Internal Server Error",
        502 => "Bad Gateway",
        503 => "Service Unavailable",
        _ => "Status",
    };
}

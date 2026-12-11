using System.Buffers;
using System.Text.Json;
using WoodRun.Pdk.Tracing;

namespace WoodRun.Plugins.Observability.Zipkin;

internal sealed class ZipkinSpanWriter(string localServiceName, string? defaultServiceName)
{
    private const string Ipv4 = "ipv4";
    private const string Ipv6 = "ipv6";

    public byte[] Write(IReadOnlyList<ZipkinSpan> spans)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartArray();
            foreach (var span in spans)
            {
                WriteSpan(writer, span);
            }

            writer.WriteEndArray();
        }

        return buffer.WrittenSpan.ToArray();
    }

    private void WriteSpan(Utf8JsonWriter writer, ZipkinSpan span)
    {
        writer.WriteStartObject();
        writer.WriteString("traceId", TraceIds.ToHex(span.TraceId));
        writer.WriteString("name", span.Name);
        if (span.ParentId is { } parentId)
        {
            writer.WriteString("parentId", TraceIds.ToHex(parentId));
        }

        writer.WriteString("id", TraceIds.ToHex(span.SpanId));
        writer.WriteString("kind", span.Kind);
        writer.WriteNumber("timestamp", span.Timestamp);
        if (span.Duration is { } duration)
        {
            writer.WriteNumber("duration", duration);
        }

        writer.WriteStartObject("localEndpoint");
        writer.WriteString("serviceName", localServiceName);
        writer.WriteEndObject();
        WriteRemoteEndpoint(writer, span);
        WriteTags(writer, span.Tags);
        WriteAnnotations(writer, span.Annotations);
        writer.WriteEndObject();
    }

    private void WriteRemoteEndpoint(Utf8JsonWriter writer, ZipkinSpan span)
    {
        var serviceName = span.ServiceName ?? defaultServiceName;
        if (span.Port is null && serviceName is null)
        {
            writer.WriteNull("remoteEndpoint");
            return;
        }

        writer.WriteStartObject("remoteEndpoint");
        if (serviceName is not null)
        {
            writer.WriteString("serviceName", serviceName);
        }

        if (span.Port is { } port)
        {
            writer.WriteNumber("port", port);
        }

        if (span.Ip is { } ip)
        {
            writer.WriteString(ip.Contains(':', StringComparison.Ordinal) ? Ipv6 : Ipv4, ip);
        }

        writer.WriteEndObject();
    }

    private static void WriteTags(Utf8JsonWriter writer, IReadOnlyDictionary<string, string>? tags)
    {
        var started = false;
        foreach (var (key, value) in tags ?? new Dictionary<string, string>())
        {
            if (value.Length == 0)
            {
                continue;
            }

            if (!started)
            {
                writer.WriteStartObject("tags");
                started = true;
            }

            writer.WriteString(key, value);
        }

        if (started)
        {
            writer.WriteEndObject();
        }
    }

    private static void WriteAnnotations(Utf8JsonWriter writer, IReadOnlyList<ZipkinAnnotation>? annotations)
    {
        if (annotations is null)
        {
            return;
        }

        writer.WriteStartArray("annotations");
        foreach (var annotation in annotations)
        {
            writer.WriteStartObject();
            writer.WriteString("value", annotation.Value);
            writer.WriteNumber("timestamp", annotation.Timestamp);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}

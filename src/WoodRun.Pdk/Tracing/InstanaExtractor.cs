namespace WoodRun.Pdk.Tracing;

internal sealed class InstanaExtractor : ITraceExtractor
{
    private const string TraceIdHeader = "x-instana-t";
    private const string SpanIdHeader = "x-instana-s";
    private const string LevelHeader = "x-instana-l";

    public IReadOnlyList<string> Headers { get; } = [TraceIdHeader, SpanIdHeader, LevelHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        var traceId = headers.Value(TraceIdHeader);
        if (traceId is null)
        {
            return null;
        }

        var traceHex = HexPrefix(traceId);
        if (traceHex.Length is not 16 and not 32)
        {
            headers.Warn("x-instana-t header invalid; ignoring.");
        }

        var spanId = headers.Value(SpanIdHeader);
        if (spanId is null)
        {
            return null;
        }

        var spanHex = HexPrefix(spanId);
        if (spanHex.Length == 0)
        {
            headers.Warn("x-instana-s header invalid; ignoring.");
        }

        var level = headers.Value(LevelHeader);
        return new TraceContext
        {
            TraceId = traceHex.Length == 0 ? null : TraceIds.FromHex(traceHex),
            SpanId = spanHex.Length == 0 ? null : TraceIds.FromHex(spanHex),
            ShouldSample = level is not null && level.StartsWith('1'),
        };
    }

    private static string HexPrefix(string value)
    {
        var length = 0;
        while (length < value.Length && char.IsAsciiHexDigit(value[length]))
        {
            length++;
        }

        return value[..length];
    }
}

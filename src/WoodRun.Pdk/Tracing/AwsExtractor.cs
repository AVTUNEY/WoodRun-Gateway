namespace WoodRun.Pdk.Tracing;

internal sealed class AwsExtractor : ITraceExtractor
{
    private const string TraceHeader = "x-amzn-trace-id";
    private const string TraceIdKey = "Root";
    private const string ParentIdKey = "Parent";
    private const string SampledKey = "Sampled";
    private const string Version = "1";
    private const int TraceIdLength = 35;
    private const int TimestampLength = 8;
    private const int UniqueIdLength = 24;
    private const int ParentIdLength = 16;

    public IReadOnlyList<string> Headers { get; } = [TraceHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        var header = headers.Value(TraceHeader);
        if (header is null)
        {
            return null;
        }

        var context = new TraceContext();
        foreach (var pair in header.Split(';'))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var key = (separator < 0 ? pair : pair[..separator]).Trim();
            var value = separator < 0 ? "" : pair[(separator + 1)..].Trim();
            if (Apply(context, key, value) is { } error)
            {
                headers.Warn(error);
                return null;
            }
        }

        return context;
    }

    private static string? Apply(TraceContext context, string key, string value)
    {
        switch (key)
        {
            case TraceIdKey:
                var parts = value.Split('-');
                if (value.Length != TraceIdLength || parts.Length != 3 || parts[0] != Version || !TraceIds.IsHex(parts[1]) || !TraceIds.IsHex(parts[2])
                    || parts[1].Length != TimestampLength || parts[2].Length != UniqueIdLength)
                {
                    return "invalid aws header trace id; ignoring.";
                }

                context.TraceId = TraceIds.FromHex(string.Concat(parts[1], parts[2]));
                return null;
            case ParentIdKey:
                if (value.Length != ParentIdLength)
                {
                    return "invalid aws header parent id; ignoring.";
                }

                context.SpanId = TraceIds.FromHex(value);
                return null;
            case SampledKey:
                if (value is not "0" and not "1")
                {
                    return "invalid aws header sampled flag; ignoring.";
                }

                context.ShouldSample = value == "1";
                return null;
            default:
                return null;
        }
    }
}

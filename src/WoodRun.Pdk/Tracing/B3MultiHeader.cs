namespace WoodRun.Pdk.Tracing;

internal static class B3MultiHeader
{
    private const string TraceIdHeader = "x-b3-traceid";
    private const string SpanIdHeader = "x-b3-spanid";
    private const string ParentIdHeader = "x-b3-parentspanid";
    private const string SampledHeader = "x-b3-sampled";
    private const string FlagsHeader = "x-b3-flags";
    private const string Debug = "1";

    public static B3Header Read(TraceHeaders headers)
    {
        var shouldSample = SampledFlag.Read(headers, SampledHeader);
        var flags = headers.Value(FlagsHeader);
        if (flags == Debug)
        {
            shouldSample = true;
        }
        else if (headers.Has(FlagsHeader))
        {
            headers.Warn("x-b3-flags header invalid; ignoring.");
        }

        var invalid = false;
        var traceId = Id(headers, TraceIdHeader, true, ref invalid);
        var spanId = Id(headers, SpanIdHeader, false, ref invalid);
        var parentId = Id(headers, ParentIdHeader, false, ref invalid);
        return new B3Header(traceId, spanId, parentId, shouldSample, flags, invalid);
    }

    private static string? Id(TraceHeaders headers, string name, bool allowLong, ref bool invalid)
    {
        if (!headers.Has(name))
        {
            return null;
        }

        var value = headers.Value(name);
        var validLength = value is not null && (value.Length == 16 || (allowLong && value.Length == 32));
        if (!validLength || !TraceIds.IsHex(value))
        {
            headers.Warn(string.Concat(name, " header invalid; ignoring."));
            invalid = true;
            return null;
        }

        return value;
    }
}

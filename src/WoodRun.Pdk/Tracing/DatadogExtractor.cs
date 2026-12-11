using System.Text.RegularExpressions;

namespace WoodRun.Pdk.Tracing;

internal sealed partial class DatadogExtractor : ITraceExtractor
{
    private const string TraceIdHeader = "x-datadog-trace-id";
    private const string ParentIdHeader = "x-datadog-parent-id";
    private const string PriorityHeader = "x-datadog-sampling-priority";

    public IReadOnlyList<string> Headers { get; } = [TraceIdHeader, ParentIdHeader, PriorityHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        bool? shouldSample = headers.Value(PriorityHeader) switch
        {
            "1" or "2" => true,
            "0" or "-1" => false,
            _ => null,
        };
        if (shouldSample is null && headers.Has(PriorityHeader))
        {
            headers.Warn("x-datadog-sampling-priority header invalid; ignoring.");
            return null;
        }

        var traceId = Digits(headers, TraceIdHeader);
        var parentId = Digits(headers, ParentIdHeader);
        if (traceId is null)
        {
            parentId = null;
        }

        return new TraceContext
        {
            TraceId = traceId is null ? null : TraceIds.FromDecimal(traceId),
            SpanId = parentId is null ? null : TraceIds.FromDecimal(parentId),
            ShouldSample = shouldSample,
        };
    }

    private static string? Digits(TraceHeaders headers, string name)
    {
        if (!headers.Has(name))
        {
            return null;
        }

        var value = headers.Value(name);
        var match = value is null ? null : DecimalPattern().Match(value);
        if (match is { Success: true })
        {
            return match.Groups[1].Value;
        }

        headers.Warn(string.Concat(name, " header invalid; ignoring."));
        return null;
    }

    [GeneratedRegex(@"^[ \t\n\v\f\r]*([0-9]+)[ \t\n\v\f\r]*$", RegexOptions.CultureInvariant)]
    private static partial Regex DecimalPattern();
}

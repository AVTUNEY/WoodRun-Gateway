using System.Text.RegularExpressions;

namespace WoodRun.Pdk.Tracing;

internal sealed partial class GcpExtractor : ITraceExtractor
{
    private const string TraceHeader = "x-cloud-trace-context";

    public IReadOnlyList<string> Headers { get; } = [TraceHeader];

    public TraceContext? Read(TraceHeaders headers)
    {
        var header = headers.Value(TraceHeader);
        if (header is null)
        {
            return null;
        }

        var match = Pattern().Match(header);
        if (!match.Success)
        {
            headers.Warn("invalid GCP header; ignoring.");
            return null;
        }

        return new TraceContext
        {
            TraceId = TraceIds.FromHex(match.Groups["trace"].Value),
            SpanId = TraceIds.FromDecimal(match.Groups["span"].Value),
            ShouldSample = match.Groups["flags"].Value == "1",
        };
    }

    [GeneratedRegex("^(?<trace>[0-9a-f]{32})/(?<span>[0-9]{1,20})(;o=(?<flags>[0-9]))?$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}

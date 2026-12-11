using System.Text.RegularExpressions;

namespace WoodRun.Pdk.Tracing;

internal static partial class B3SingleHeader
{
    private const string HeaderName = "b3";
    private const string Tracestate = "tracestate";
    private const string TracestatePrefix = "b3=";
    private const string Sampled = "1";
    private const string Debug = "d";
    private const string NotSampled = "0";

    public static B3Header? Read(TraceHeaders headers)
    {
        var value = headers.Has(HeaderName) ? headers.Value(HeaderName) : FromTracestate(headers);
        return value switch
        {
            null => null,
            Sampled => new B3Header(null, null, null, true, null, false),
            Debug => new B3Header(null, null, null, true, Sampled, false),
            NotSampled => new B3Header(null, null, null, false, null, false),
            _ => Parse(value, headers),
        };
    }

    private static B3Header Parse(string value, TraceHeaders headers)
    {
        var match = Pattern().Match(value);
        var traceId = match.Groups["trace"].Value;
        var parentId = match.Groups["parent"].Value;
        if (!match.Success || traceId.Length is not 16 and not 32 || parentId.Length is not 0 and not 16)
        {
            headers.Warn("b3 single header invalid; ignoring.");
            return new B3Header(null, null, null, null, null, true);
        }

        var sampled = match.Groups["sampled"].Value;
        bool? shouldSample = sampled switch
        {
            Sampled or Debug => true,
            NotSampled => false,
            _ => null,
        };
        return new B3Header(traceId, match.Groups["span"].Value, parentId.Length == 0 ? null : parentId, shouldSample, sampled == Debug ? Sampled : null, false);
    }

    private static string? FromTracestate(TraceHeaders headers)
    {
        foreach (var entry in headers.All(Tracestate))
        {
            if (entry.StartsWith(TracestatePrefix, StringComparison.Ordinal) && entry.Length > TracestatePrefix.Length)
            {
                return entry[TracestatePrefix.Length..];
            }
        }

        return null;
    }

    [GeneratedRegex("^(?<trace>[0-9a-fA-F]+)-(?<span>[0-9a-fA-F]{16})-?(?<sampled>[01d]?)-?(?<parent>[0-9a-fA-F]*)$", RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();
}

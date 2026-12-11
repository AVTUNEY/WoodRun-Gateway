using System.Text.RegularExpressions;
using Microsoft.Extensions.Primitives;

namespace WoodRun.Plugins.Observability.Zipkin;

internal static partial class ZipkinRequestTags
{
    private const char Separator = ';';
    private const string ErrorPrefix = "Could not parse the following Zipkin tags: ";
    private const string ErrorSeparator = ", ";

    public static string? Parse(StringValues headers, IDictionary<string, string> tags)
    {
        ArgumentNullException.ThrowIfNull(tags);
        List<string>? errors = null;
        foreach (var header in headers)
        {
            ParseHeader(header ?? "", tags, ref errors);
        }

        return errors is null ? null : string.Concat(ErrorPrefix, string.Join(ErrorSeparator, errors));
    }

    private static void ParseHeader(string header, IDictionary<string, string> tags, ref List<string>? errors)
    {
        foreach (var range in header.AsSpan().Split(Separator))
        {
            var item = header[range];
            if (item.Length == 0)
            {
                continue;
            }

            var match = TagPattern().Match(item);
            if (match.Success)
            {
                tags[match.Groups[1].Value] = match.Groups[2].Value;
            }
            else
            {
                (errors ??= []).Add(item);
            }
        }
    }

    [GeneratedRegex(@"^[ \t\n\v\f\r]*([^ \t\n\v\f\r]+)[ \t\n\v\f\r]*=[ \t\n\v\f\r]*(.*[^ \t\n\v\f\r])[ \t\n\v\f\r]*\z", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();
}

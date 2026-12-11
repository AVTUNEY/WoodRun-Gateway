using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Transform.GrpcGateway;

internal static partial class GrpcGatewayPathTemplate
{
    private const string SingleSegment = "([^/]+)";

    public static (Regex? Pattern, string? Error, IReadOnlyList<string> Names) Compile(string template)
    {
        var names = new List<string>();
        var pattern = Variable().Replace("^" + template + "$", match =>
        {
            names.Add(match.Groups[1].Value);
            var segments = match.Groups[2].Value;
            return segments is "" or "*"
                ? SingleSegment
                : "(" + segments.Replace("**", ".+", StringComparison.Ordinal).Replace("*", "[^/]+", StringComparison.Ordinal) + ")";
        });
        try
        {
            return (new Regex(pattern, RegexOptions.CultureInvariant), null, names);
        }
        catch (ArgumentException exception)
        {
            return (null, exception.Message, names);
        }
    }

    [GeneratedRegex(@"\{([-_.~0-9a-zA-Z]+)=?((?:(?:\*|\*\*|[-_.~0-9a-zA-Z])/?)+)?\}", RegexOptions.CultureInvariant)]
    private static partial Regex Variable();
}

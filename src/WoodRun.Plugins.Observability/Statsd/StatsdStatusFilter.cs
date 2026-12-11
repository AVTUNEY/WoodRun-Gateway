using System.Globalization;
using System.Text.RegularExpressions;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed partial class StatsdStatusFilter(IReadOnlyList<string>? allowStatusCodes)
{
    private const int StartGroup = 1;
    private const int EndGroup = 2;

    private readonly (int Start, int End)?[]? _ranges = allowStatusCodes?.Select(Split).ToArray();

    public bool Allows(int status)
    {
        if (_ranges is null)
        {
            return true;
        }

        foreach (var range in _ranges)
        {
            if (range is not { } bounds)
            {
                return false;
            }

            if (status >= bounds.Start && status <= bounds.End)
            {
                return true;
            }
        }

        return false;
    }

    private static (int Start, int End)? Split(string range)
    {
        var match = StatusCodesByDash().Match(range);
        return match.Success
            ? (int.Parse(match.Groups[StartGroup].ValueSpan, CultureInfo.InvariantCulture), int.Parse(match.Groups[EndGroup].ValueSpan, CultureInfo.InvariantCulture))
            : null;
    }

    [GeneratedRegex("([0-9][0-9][0-9])-([0-9][0-9][0-9])", RegexOptions.CultureInvariant)]
    private static partial Regex StatusCodesByDash();
}

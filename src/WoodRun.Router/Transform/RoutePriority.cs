using System.Text;

namespace WoodRun.Router.Transform;

public static class RoutePriority
{
    private const int MaxHeaderCount = 255;
    private const ulong PlainHostOnlyBit = 1UL << 60;
    private const ulong RegexUrlBit = 1UL << 51;
    private const ulong ExpressionOnlyBits = 0xFFUL << 56;
    private const int MatchWeightShift = 61;
    private const int HeadersShift = 52;
    private const int RegexPriorityShift = 19;
    private const int UriLengthMask = 0x7FFFF;

    public static ulong Of(RouteMatchFields route)
    {
        ArgumentNullException.ThrowIfNull(route);
        if (route.Expression is not null)
        {
            return ExpressionOnlyBits | (ulong)(route.Priority ?? 0);
        }

        if (route.IsStream)
        {
            return StreamPriority.Of(route);
        }

        var headersCount = Math.Min(route.Headers?.Count ?? 0, MaxHeaderCount);
        var plainHostOnly = route.Hosts is not null && !route.Hosts.Any(static host => host.Contains('*', StringComparison.Ordinal));
        var paths = route.Paths;
        var regexUrl = paths is { Count: > 0 } && TraditionalExpression.IsRegexPath(paths[0]);
        var uriLength = paths is { Count: > 0 } && !regexUrl ? Encoding.UTF8.GetByteCount(paths[0]) : 0;
        var low = LuaShift(MatchWeight(route, headersCount), MatchWeightShift)
            | LuaShift(headersCount, HeadersShift)
            | LuaShift(regexUrl ? route.RegexPriority ?? 0 : 0, RegexPriorityShift)
            | (uriLength & UriLengthMask);
        return (ulong)(long)low | (plainHostOnly ? PlainHostOnlyBit : 0) | (regexUrl ? RegexUrlBit : 0);
    }

    private static int LuaShift(long value, int offset) => unchecked((int)((uint)value << (offset & 31)));

    private static int MatchWeight(RouteMatchFields route, int headersCount)
    {
        var weight = 0;
        weight += IsSet(route.Sources) ? 1 : 0;
        weight += IsSet(route.Destinations) ? 1 : 0;
        weight += IsSet(route.Methods) ? 1 : 0;
        weight += IsSet(route.Hosts) ? 1 : 0;
        weight += headersCount > 0 ? 1 : 0;
        weight += IsSet(route.Snis) ? 1 : 0;
        weight += IsSet(route.Paths) ? 1 : 0;
        return weight;
    }

    private static bool IsSet<T>(IReadOnlyList<T>? values) => values is { Count: > 0 };
}

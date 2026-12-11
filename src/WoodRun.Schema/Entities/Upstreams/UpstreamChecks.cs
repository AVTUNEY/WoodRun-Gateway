using System.Text.RegularExpressions;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Schema.Entities.Upstreams;

internal static partial class UpstreamChecks
{
    private const string HashOn = "hash_on";
    private const string HashFallback = "hash_fallback";

    public static LuaPattern HeaderPattern { get; } = new("^header$", Header());

    public static LuaPattern CookiePattern { get; } = new("^cookie$", Cookie());

    public static LuaPattern NonePattern { get; } = new("^none$", None());

    public static LuaPattern ConsumerPattern { get; } = new("^consumer$", Consumer());

    public static LuaPattern IpPattern { get; } = new("^ip$", Ip());

    public static LuaPattern PathPattern { get; } = new("^path$", Path());

    public static LuaPattern QueryArgPattern { get; } = new("^query_arg$", QueryArg());

    public static LuaPattern UriCapturePattern { get; } = new("^uri_capture$", UriCapture());

    public static IReadOnlyList<EntityCheck> All { get; } =
    [
        Requires(HashOn, HeaderPattern, "hash_on_header"),
        Requires(HashFallback, HeaderPattern, "hash_fallback_header"),
        Requires(HashOn, CookiePattern, "hash_on_cookie"),
        Requires(HashFallback, CookiePattern, "hash_on_cookie"),
        FallbackOneOf(NonePattern, ["none"]),
        FallbackOneOf(CookiePattern, ["none"]),
        FallbackOneOf(ConsumerPattern, ["none", "ip", "header", "cookie", "path", "query_arg", "uri_capture"]),
        FallbackOneOf(IpPattern, ["none", "consumer", "header", "cookie", "path", "query_arg", "uri_capture"]),
        FallbackOneOf(PathPattern, ["none", "consumer", "header", "cookie", "query_arg", "ip", "uri_capture"]),
        new DistinctCheck(["hash_on_header", "hash_fallback_header"]),
        Requires(HashOn, QueryArgPattern, "hash_on_query_arg"),
        Requires(HashFallback, QueryArgPattern, "hash_fallback_query_arg"),
        new DistinctCheck(["hash_on_query_arg", "hash_fallback_query_arg"]),
        Requires(HashOn, UriCapturePattern, "hash_on_uri_capture"),
        Requires(HashFallback, UriCapturePattern, "hash_fallback_uri_capture"),
        new DistinctCheck(["hash_on_uri_capture", "hash_fallback_uri_capture"]),
    ];

    private static ConditionalCheck Requires(string ifField, LuaPattern value, string thenField) => new()
    {
        IfField = ifField,
        IfMatch = new FieldDefinition { Match = value },
        ThenField = thenField,
        ThenMatch = new FieldDefinition { Required = true },
    };

    private static ConditionalCheck FallbackOneOf(LuaPattern hashOn, IReadOnlyList<string> allowed) => new()
    {
        IfField = HashOn,
        IfMatch = new FieldDefinition { Match = hashOn },
        ThenField = HashFallback,
        ThenMatch = new FieldDefinition { OneOf = CommonTypedefs.Literals(allowed) },
    };

    [GeneratedRegex(@"^header\z", RegexOptions.CultureInvariant)]
    private static partial Regex Header();

    [GeneratedRegex(@"^cookie\z", RegexOptions.CultureInvariant)]
    private static partial Regex Cookie();

    [GeneratedRegex(@"^none\z", RegexOptions.CultureInvariant)]
    private static partial Regex None();

    [GeneratedRegex(@"^consumer\z", RegexOptions.CultureInvariant)]
    private static partial Regex Consumer();

    [GeneratedRegex(@"^ip\z", RegexOptions.CultureInvariant)]
    private static partial Regex Ip();

    [GeneratedRegex(@"^path\z", RegexOptions.CultureInvariant)]
    private static partial Regex Path();

    [GeneratedRegex(@"^query_arg\z", RegexOptions.CultureInvariant)]
    private static partial Regex QueryArg();

    [GeneratedRegex(@"^uri_capture\z", RegexOptions.CultureInvariant)]
    private static partial Regex UriCapture();
}

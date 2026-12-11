using WoodRun.Core.Routing;
using WoodRun.Core.Tools;
using WoodRun.Schema.Entities.Routes;

namespace WoodRun.Schema.Typedefs;

internal static class PathValidators
{
    private const string InvalidPathPrefix = "invalid path: '";
    private const string InvalidPathSuffix = "' (characters outside of the reserved list of RFC 3986 found)";
    private const string InvalidEncodingPrefix = "invalid url-encoded value: '";
    private const string NonNormalizedPrefix = "non-normalized path, consider use '";
    private const string NonNormalizedSuffix = "' instead";
    private const string InvalidRegexPrefix = "invalid regex: '";
    private const string InvalidRegexMiddle = "' (PCRE returned: ";
    private const string InvalidRegexSuffix = ")";
    private const string EncodedStandIn = "___";
    private const char RegexMarker = '~';
    private const char PercentCharacter = '%';
    private const char Quote = '\'';

    public static PathCheck CheckPath(string path)
    {
        if (!TypedefPatterns.Rfc3986Path.IsFoundIn(path))
        {
            return new PathCheck(InvalidPathPrefix + path + InvalidPathSuffix, PathErrorKind.Rfc3986);
        }

        var raw = TypedefPatterns.PercentTriplet.Regex.Replace(path, EncodedStandIn);
        if (!raw.Contains(PercentCharacter, StringComparison.Ordinal))
        {
            return PathCheck.Ok;
        }

        var stray = TypedefPatterns.StrayPercent.Regex.Match(raw).Value;
        return new PathCheck(InvalidEncodingPrefix + stray + Quote, PathErrorKind.Percent);
    }

    public static string? FindPathError(string path) => CheckPath(path).Error;

    public static string? FindRouterPathError(string path, IRouteSyntaxValidator syntax)
    {
        var check = CheckPath(path);
        if (check.Kind == PathErrorKind.Percent)
        {
            return check.Error;
        }

        if (path[0] != RegexMarker)
        {
            var normalized = UriNormalizer.Normalize(path, mergeSlashes: true);
            return path == normalized ? null : NonNormalizedPrefix + normalized + NonNormalizedSuffix;
        }

        var regex = path[1..];
        var error = syntax.FindPathRegexError(regex);
        return error is null ? null : InvalidRegexPrefix + regex + InvalidRegexMiddle + error + InvalidRegexSuffix;
    }
}

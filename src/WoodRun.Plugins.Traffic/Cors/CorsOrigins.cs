using System.Text.RegularExpressions;
using WoodRun.Core.Patterns;
using WoodRun.Pdk.Responses;

namespace WoodRun.Plugins.Traffic.Cors;

internal sealed partial class CorsOrigins
{
    public const string AllowOrigin = "Access-Control-Allow-Origin";

    private const string Any = "*";
    private const string Vary = "vary";
    private const string Origin = "Origin";

    private readonly bool _allowAll;
    private readonly string? _single;
    private readonly bool _listHasAny;
    private readonly CorsOrigin[] _entries;

    public CorsOrigins(IReadOnlyList<string>? origins)
    {
        origins ??= [];
        _allowAll = origins.Count == 0 || (origins.Count == 1 && origins[0] == Any);
        _single = origins.Count == 1 && Literal().IsMatch(origins[0]) ? origins[0] : null;
        _listHasAny = origins.Contains(Any);
        _entries = [.. origins.Where(static origin => origin != Any).Select(Compile)];
    }

    public bool Configure(ClientResponse response, bool headerFilter, string? requestOrigin)
    {
        if (_allowAll)
        {
            response.SetHeader(AllowOrigin, Any);
            return true;
        }

        AddVary(response, headerFilter);
        if (_single is not null)
        {
            response.SetHeader(AllowOrigin, _single);
            return false;
        }

        if (!string.IsNullOrEmpty(requestOrigin))
        {
            if (_listHasAny)
            {
                response.SetHeader(AllowOrigin, Any);
                return true;
            }

            var normalized = OriginUrl.Normalize(requestOrigin);
            foreach (var entry in _entries)
            {
                if (entry.Matches(normalized))
                {
                    response.SetHeader(AllowOrigin, normalized.Domain);
                    return false;
                }
            }
        }

        response.ClearHeader(AllowOrigin);
        return false;
    }

    public static void AddVary(ClientResponse response, bool headerFilter)
    {
        if (headerFilter)
        {
            response.AddHeader(Vary, Origin);
            return;
        }

        response.SetHeader(Vary, Origin);
    }

    private static CorsOrigin Compile(string entry)
    {
        if (!MaybeRegex().IsMatch(entry))
        {
            return new CorsOrigin(OriginUrl.Normalize(entry).Domain, null, ByHost: !entry.Contains(':', StringComparison.Ordinal));
        }

        var pattern = entry.EndsWith('$') ? entry : entry + "$";
        pattern = pattern.StartsWith('^') ? pattern[1..] : pattern;
        var regex = CompatRegex.Create(@"\A(?:" + pattern + ")", RegexDialect.Pcre).Regex;
        return new CorsOrigin(null, regex, ByHost: !pattern.Contains(':', StringComparison.Ordinal));
    }

    [GeneratedRegex(@"^[A-Za-z0-9.:/-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex Literal();

    [GeneratedRegex("[^A-Za-z0-9.:/-]", RegexOptions.CultureInvariant)]
    private static partial Regex MaybeRegex();
}

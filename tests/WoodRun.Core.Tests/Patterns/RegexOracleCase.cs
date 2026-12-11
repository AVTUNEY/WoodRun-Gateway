using System.Text.Json;
using WoodRun.Core.Patterns;

namespace WoodRun.Core.Tests.Patterns;

public sealed record RegexOracleCase(string Id, RegexDialect Dialect, string Pattern, string Flags, bool Accepted, IReadOnlyList<RegexOracleResult> Results)
{
    private static readonly Dictionary<string, RegexOracleCase> _cases = Load();

    public static IEnumerable<string> Ids => _cases.Keys.Order(StringComparer.Ordinal);

    public static RegexOracleCase Get(string id) => _cases[id];

    private static Dictionary<string, RegexOracleCase> Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Patterns", "Fixtures", "regex-oracle.jsonl");
        return File.ReadLines(path).Select(Parse).ToDictionary(static item => item.Id, StringComparer.Ordinal);
    }

    private static RegexOracleCase Parse(string line)
    {
        var root = JsonDocument.Parse(line).RootElement;
        var dialect = root.GetProperty("dialect").GetString() switch
        {
            "pcre" => RegexDialect.Pcre,
            "rust-path" => RegexDialect.RustRoutePath,
            _ => RegexDialect.Rust,
        };
        var results = root.GetProperty("results").EnumerateArray()
            .Select(static result => new RegexOracleResult(
                result.GetProperty("subject").GetString()!,
                result.GetProperty("matched").GetBoolean(),
                [.. result.GetProperty("groups").EnumerateArray().Select(static group => group.GetString())]))
            .ToList();
        return new RegexOracleCase(
            root.GetProperty("id").GetString()!,
            dialect,
            root.GetProperty("pattern").GetString()!,
            root.GetProperty("flags").GetString()!,
            root.GetProperty("accepted").GetBoolean(),
            results);
    }
}

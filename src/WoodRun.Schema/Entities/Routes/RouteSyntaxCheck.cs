using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Entities.Routes;

internal sealed partial class RouteSyntaxCheck(RouterFlavor flavor, IRouteSyntaxValidator syntax)
{
    private const string FailurePrefix = "Router Expression failed validation: ";
    private const string ExpressionWithOthers =
        "cannot set 'expression' with 'methods', 'hosts', 'paths', 'headers', 'snis', 'sources' or 'destinations' simultaneously";
    private const string ExpressionWithRegexPriority = "cannot set 'regex_priority' with 'expression' simultaneously";
    private const string PriorityWithOthers =
        "cannot set 'priority' with 'methods', 'hosts', 'paths', 'headers', 'snis', 'sources' or 'destinations' simultaneously";
    private const string IllFormedSegments = "illformed http.path.segments.* field";
    private const string SegmentsPrefix = "http.path.segments.";
    private const string SegmentsLength = "len";

    private static readonly string[] _matchingFields = ["snis", "sources", "destinations", "methods", "hosts", "paths", "headers"];

    public static IReadOnlyList<string> FieldSources { get; } =
        ["id", "protocols", "snis", "sources", "destinations", "methods", "hosts", "paths", "headers", "expression", "regex_priority", "priority"];

    public CheckResult Check(JsonObject route)
    {
        var expressionEmpty = route["expression"] is null;
        var othersEmpty = _matchingFields.All(name => IsEmptyField(route[name]));
        if (expressionEmpty && othersEmpty)
        {
            return CheckResult.Ok;
        }

        var conflict = FindConflict(route, expressionEmpty, othersEmpty);
        if (conflict is not null)
        {
            return Fail(conflict);
        }

        var result = syntax.ValidateRoute(route, flavor);
        if (!result.IsValid)
        {
            return Fail(result.Error!);
        }

        return result.Fields.Any(IsIllFormedSegmentsField) ? Fail(IllFormedSegments) : CheckResult.Ok;
    }

    private static string? FindConflict(JsonObject route, bool expressionEmpty, bool othersEmpty)
    {
        if (!expressionEmpty && !othersEmpty)
        {
            return ExpressionWithOthers;
        }

        if (!expressionEmpty && !IsUnset(route["regex_priority"]))
        {
            return ExpressionWithRegexPriority;
        }

        return !othersEmpty && !IsUnset(route["priority"]) ? PriorityWithOthers : null;
    }

    private static bool IsIllFormedSegmentsField(string field)
    {
        if (!field.Contains(SegmentsPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var suffix = field.Length > SegmentsPrefix.Length ? field[SegmentsPrefix.Length..] : "";
        if (suffix == SegmentsLength)
        {
            return false;
        }

        var match = SegmentsSuffix().Match(suffix);
        return !match.Success || (match.Groups[2].Success && ParseIndex(match.Groups[1].Value) >= ParseIndex(match.Groups[3].Value));
    }

    private static double ParseIndex(string digits) => double.Parse(digits, CultureInfo.InvariantCulture);

    private static bool IsEmptyField(JsonNode? value) => value is null || LuaValues.IsEmptyTable(value);

    private static bool IsUnset(JsonNode? value) => value is null || (LuaValues.TryGetNumber(value, out var number) && number == 0);

    private static CheckResult Fail(string message) => CheckResult.Fail(FailurePrefix + message);

    [GeneratedRegex(@"^(0|[1-9][0-9]*)(_([1-9][0-9]*))?$", RegexOptions.CultureInvariant)]
    private static partial Regex SegmentsSuffix();
}

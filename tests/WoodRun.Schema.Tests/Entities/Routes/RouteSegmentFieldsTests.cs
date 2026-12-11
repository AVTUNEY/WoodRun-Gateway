using WoodRun.Core;
using WoodRun.Core.Routing;
using WoodRun.Schema.Entities.Routes;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RouteSegmentFieldsTests
{
    public static IReadOnlyList<string> WrongExpressions { get; } =
    [
        "http.path.segments.len0   == 10",
        "http.path.segments.len_a  == 10",
        "http.path.segments.len    == \"10\"",
        "http.path.segments.       == \"foo\"",
        "http.path.segments.abc    == \"foo\"",
        "http.path.segments.a_c    == \"foo\"",
        "http.path.segments.1_2_3  == \"foo\"",
        "http.path.segments.1_     == \"foo\"",
        "http.path.segments._1     == \"foo\"",
        "http.path.segments.2_1    == \"foo\"",
        "http.path.segments.1_1    == \"foo\"",
        "http.path.segments.01_2   == \"foo\"",
        "http.path.segments.001_2  == \"foo\"",
        "http.path.segments.1_03   == \"foo\"",
    ];

    [Fact(DisplayName = "rejects ill-formed http.path.segments.* fields reported by the route syntax validator")]
    public void Rejects_ill_formed_segment_fields()
    {
        foreach (var expression in WrongExpressions.Where(static expression => !expression.Contains("len    ", StringComparison.Ordinal)))
        {
            var field = expression.Split(' ')[0];
            ErrorAssert.Equal(
                """{"@entity": ["Router Expression failed validation: illformed http.path.segments.* field"]}""",
                Validate(field));
        }
    }

    [Fact(DisplayName = "accepts well-formed http.path.segments.* fields reported by the route syntax validator")]
    public void Accepts_well_formed_segment_fields()
    {
        foreach (var field in new[] { "http.path.segments.0", "http.path.segments.1", "http.path.segments.20_30", "http.path.segments.len" })
        {
            ErrorAssert.Valid(Validate(field));
        }
    }

    [Fact(DisplayName = "prefixes route syntax errors with the router expression message")]
    public void Prefixes_route_syntax_errors()
    {
        var routes = EntityTestSchemas.Routes(RouterFlavor.Expressions, new StubSyntax(RouteSyntaxResult.Fail("syntax error")));
        var route = EntityTestSchemas.Insert(routes, """{"protocols": ["http"], "expression": "http.path == \"/\"", "priority": 1}""");

        ErrorAssert.Equal("""{"@entity": ["Router Expression failed validation: syntax error"]}""", routes.Validate(route));
    }

    private static ValidationResult Validate(string field)
    {
        var routes = EntityTestSchemas.Routes(RouterFlavor.Expressions, new StubSyntax(new RouteSyntaxResult([field], null)));
        var route = EntityTestSchemas.Insert(routes, """{"protocols": ["http"], "expression": "true", "priority": 100}""");
        return routes.Validate(route);
    }

    private sealed class StubSyntax(RouteSyntaxResult result) : IRouteSyntaxValidator
    {
        public string? FindPathRegexError(string regex) => null;

        public RouteSyntaxResult ValidateRoute(JsonObject route, RouterFlavor flavor) => result;
    }
}

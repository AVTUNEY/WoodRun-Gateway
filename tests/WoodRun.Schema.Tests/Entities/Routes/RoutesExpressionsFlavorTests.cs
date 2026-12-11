using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesExpressionsFlavorTests
{
    private const RouterFlavor Flavor = RouterFlavor.Expressions;

    private static readonly Dictionary<string, string> _others = new(StringComparer.Ordinal)
    {
        ["methods"] = """["GET", "POST"]""",
        ["hosts"] = """["example.com"]""",
        ["headers"] = """{"location": ["location-1"]}""",
        ["paths"] = """["/ovo"]""",
        ["snis"] = """["example.org"]""",
        ["sources"] = """[{"ip": "127.0.0.1"}]""",
        ["destinations"] = """[{"ip": "127.0.0.1"}]""",
    };

    [Fact(DisplayName = "validates a valid route with only expression field")]
    public void Validates_a_valid_route_with_only_expression_field() => AssertValidRoute("""
        "protocols": ["http"], "expression": "(http.method == \"GET\")", "priority": 100, "strip_path": false, "preserve_host": true
        """);

    [Fact(DisplayName = "validates a valid route without expression field")]
    public void Validates_a_valid_route_without_expression_field() => AssertValidRoute("""
        "protocols": ["https"], "methods": ["GET", "POST"], "hosts": ["example.com"], "headers": {"location": ["location-1"]},
        "paths": ["/ovo"], "snis": ["example.org"], "sources": [{"ip": "127.0.0.1"}], "destinations": [{"ip": "127.0.0.1"}],
        "strip_path": false, "preserve_host": true
        """);

    [Fact(DisplayName = "fails when set 'expression' and others simultaneously")]
    public void Fails_when_set_expression_and_others_simultaneously()
    {
        foreach (var (field, value) in _others.Append(new("regex_priority", "100")))
        {
            var result = RoutesFixture.InsertAndValidate(Flavor, Route("\"expression\": \"(http.method == \\\"GET\\\")\"", field, value));
            Assert.NotNull(result.Errors?.GetTree("@entity"));
        }
    }

    [Fact(DisplayName = "fails when set 'priority' and others simultaneously")]
    public void Fails_when_set_priority_and_others_simultaneously()
    {
        foreach (var (field, value) in _others)
        {
            var result = RoutesFixture.InsertAndValidate(Flavor, Route("\"priority\": 100", field, value));
            Assert.NotNull(result.Errors?.GetTree("@entity"));
        }
    }

    [Fact(DisplayName = "fails when priority is missing")]
    public void Fails_when_priority_is_missing() =>
        Assert.NotNull(RoutesFixture.InsertAndValidate(Flavor, """{"priority": null}""").Errors?["priority"]);

    [Fact(DisplayName = "fails when priority is more than 2^46 - 1")]
    public void Fails_when_priority_is_more_than_2_to_46_minus_1() =>
        Assert.NotNull(RoutesFixture.InsertAndValidate(Flavor, """{"priority": 70368744177664}""").Errors?["priority"]);

    [Fact(DisplayName = "fails when all fields is missing")]
    public void Fails_when_all_fields_is_missing() =>
        Assert.NotNull(RoutesFixture.InsertAndValidate(Flavor, """{"expression": null}""").Errors?.GetTree("@entity"));

    [Fact(DisplayName = "fails given an invalid expression")]
    public void Fails_given_an_invalid_expression() =>
        Assert.NotNull(RoutesFixture.InsertAndValidate(Flavor, """
            {"protocols": ["http"], "priority": 100, "expression": "(http.method == \"GET\") &&"}
            """).Errors?.GetTree("@entity"));

    private static string Route(string marker, string field, string value) => $$"""
        {
          "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "protocols": ["http"], {{marker}},
          "service": {"id": "{{RoutesFixture.AnotherUuid}}"}, "{{field}}": {{value}}
        }
        """;

    private static void AssertValidRoute(string fields)
    {
        var routes = RoutesFixture.Routes(Flavor);
        var route = EntityTestSchemas.Insert(routes, $$"""
            { "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "service": {"id": "{{RoutesFixture.AnotherUuid}}"}, {{fields}} }
            """);

        Assert.NotNull(route["created_at"]);
        Assert.True(JsonNode.DeepEquals(route["created_at"], route["updated_at"]));
        ErrorAssert.Valid(routes.Validate(route));
        TestJson.Equal("false", route["strip_path"]);
    }
}

using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesTraditionalCompatibleTests
{
    [Fact(DisplayName = "validates a route with only expression field")]
    public void Validates_a_route_with_only_expression_field()
    {
        var routes = RoutesFixture.Routes(RouterFlavor.TraditionalCompatible);
        var route = EntityTestSchemas.Insert(routes, $$"""
            {
              "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "protocols": ["http"], "hosts": ["example.com"],
              "expression": "(http.method == \"GET\")", "priority": 100, "service": {"id": "{{RoutesFixture.AnotherUuid}}"}
            }
            """);

        Assert.True(JsonNode.DeepEquals(route["created_at"], route["updated_at"]));
        ErrorAssert.Equal("""{"expression": "unknown field", "priority": "unknown field"}""", routes.Validate(route));
    }
}

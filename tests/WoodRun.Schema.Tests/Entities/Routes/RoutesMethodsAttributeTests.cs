using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesMethodsAttributeTests
{
    [Theory(DisplayName = "must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_string(RouterFlavor flavor) => Assert.Equal("expected a string", MethodError(flavor, JsonValue.Create(false)));

    [Theory(DisplayName = "must be a non-empty string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_non_empty_string(RouterFlavor flavor) =>
        Assert.Equal("length must be at least 1", MethodError(flavor, JsonValue.Create("")));

    [Theory(DisplayName = "rejects invalid values")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_values(RouterFlavor flavor)
    {
        foreach (var method in new[] { "HELLO WORLD", " GET" })
        {
            Assert.Equal("invalid value: " + method, MethodError(flavor, JsonValue.Create(method)));
        }
    }

    [Theory(DisplayName = "rejects non-uppercased values")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_non_uppercased_values(RouterFlavor flavor) =>
        Assert.Equal("invalid value: get", MethodError(flavor, JsonValue.Create("get")));

    [Theory(DisplayName = "accepts valid HTTP methods")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_valid_http_methods(RouterFlavor flavor)
    {
        foreach (var method in new[] { "GET", "POST", "CUSTOM" })
        {
            ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, RoutesFixture.HttpRoute("methods", new JsonArray(method))));
        }
    }

    private static string? MethodError(RouterFlavor flavor, JsonNode method)
    {
        var result = RoutesFixture.Validate(flavor, new JsonObject { ["methods"] = new JsonArray(method), ["protocols"] = new JsonArray("http") });
        return result.Errors?.GetTree("methods")?.GetMessage(1);
    }
}

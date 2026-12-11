using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesNameAttributeTests
{
    [Theory(DisplayName = "must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_string(RouterFlavor flavor) =>
        Assert.Equal("expected a string", NameError(flavor, JsonValue.Create(false)));

    [Theory(DisplayName = "must be a non-empty string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_non_empty_string(RouterFlavor flavor) =>
        Assert.Equal("length must be at least 1", NameError(flavor, JsonValue.Create("")));

    [Theory(DisplayName = "rejects invalid names")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_names(RouterFlavor flavor)
    {
        foreach (var name in TestNames.Invalid)
        {
            Assert.Contains("invalid", NameError(flavor, JsonValue.Create(name)), StringComparison.Ordinal);
        }
    }

    [Theory(DisplayName = "accepts valid names")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_valid_names(RouterFlavor flavor)
    {
        foreach (var name in TestNames.Valid)
        {
            var route = new JsonObject
            {
                ["protocols"] = new JsonArray("http"),
                ["paths"] = new JsonArray("/"),
                ["name"] = name,
                ["service"] = new JsonObject { ["id"] = RoutesFixture.AValidUuid },
            };
            ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, route));
        }
    }

    private static string? NameError(RouterFlavor flavor, JsonNode name) =>
        RoutesFixture.Validate(flavor, new JsonObject { ["name"] = name, ["protocols"] = new JsonArray("http") }).Errors?.GetMessage("name");
}

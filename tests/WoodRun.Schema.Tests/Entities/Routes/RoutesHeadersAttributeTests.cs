using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesHeadersAttributeTests
{
    [Theory(DisplayName = "key must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Key_must_be_a_string(RouterFlavor flavor) =>
        Assert.Equal("expected a string", Errors(flavor, "[false]").GetMessage("headers"));

    [Theory(DisplayName = "cannot contain 'host' key")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Cannot_contain_host_key(RouterFlavor flavor)
    {
        foreach (var name in new[] { "host", "Host", "HoSt" })
        {
            Assert.Equal(
                "cannot contain 'host' header, which must be specified in the 'hosts' attribute",
                Errors(flavor, $$"""{"{{name}}": ["example.com"]}""").GetMessage("headers"));
        }
    }

    [Theory(DisplayName = "value must be an array")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Value_must_be_an_array(RouterFlavor flavor) =>
        Assert.Equal("expected an array", Errors(flavor, """{"location": true}""").GetMessage("headers"));

    [Theory(DisplayName = "values must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Values_must_be_a_string(RouterFlavor flavor) =>
        Assert.Equal("expected a string", Errors(flavor, """{"location": [true]}""").GetTree("headers")?.GetMessage(1));

    [Theory(DisplayName = "values must be non-empty string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Values_must_be_non_empty_string(RouterFlavor flavor) =>
        Assert.Equal("length must be at least 1", Errors(flavor, """{"location": [""]}""").GetTree("headers")?.GetMessage(1));

    private static ErrorTree Errors(RouterFlavor flavor, string headers)
    {
        var result = RoutesFixture.Validate(flavor, $$"""{"headers": {{headers}}, "protocols": ["http"]}""");
        ErrorAssert.Invalid(result);
        return result.Errors!;
    }
}

using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesAtcFlavorsTests
{
    [Theory(DisplayName = "validates a valid http route")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Validates_a_valid_http_route(RouterFlavor flavor) => AssertValid(flavor, """
        "protocols": ["http"], "methods": ["GET", "POST"], "hosts": ["example.com"], "headers": {"location": ["location-1"]},
        "paths": ["/ovo"], "regex_priority": 1, "strip_path": false, "preserve_host": true
        """);

    [Theory(DisplayName = "validates a valid stream route")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Validates_a_valid_stream_route(RouterFlavor flavor) =>
        AssertValid(flavor, """ "protocols": ["tcp"], "sources": [{"ip": "1.2.3.4", "port": 80}] """);

    [Theory(DisplayName = "fails when path is invalid")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Fails_when_path_is_invalid(RouterFlavor flavor)
    {
        var result = Validate(flavor, """ "protocols": ["http"], "paths": ["~/[abc/*/user$"] """);

        Assert.Contains("invalid regex:", result.Errors!.GetTree("paths")?.GetMessage(1), StringComparison.Ordinal);
        Assert.Null(result.Errors["@entity"]);
    }

    [Theory(DisplayName = "fails when ip address is invalid")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Fails_when_ip_address_is_invalid(RouterFlavor flavor)
    {
        var result = Validate(flavor, """ "protocols": ["tcp"], "sources": [{"ip": "x.x.x.x", "port": 80}] """);

        Assert.NotNull(result.Errors!["sources"]);
        Assert.Null(result.Errors["@entity"]);
    }

    [Theory(DisplayName = "won't fail when rust.regex update to 1.8")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Wont_fail_when_rust_regex_update_to_1_8(RouterFlavor flavor) =>
        ErrorAssert.Valid(Validate(flavor, """ "protocols": ["http"], "paths": ["~/\\/*/user$"] """));

    [Theory(DisplayName = "accepts leftmost wildcard")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_leftmost_wildcard(RouterFlavor flavor)
    {
        foreach (var sni in new[] { "*.example.org", "*.foo.bar.test" })
        {
            ErrorAssert.Valid(ValidateSni(flavor, sni));
        }
    }

    [Theory(DisplayName = "accepts rightmost wildcard")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_rightmost_wildcard(RouterFlavor flavor)
    {
        foreach (var sni in new[] { "example.*", "foo.bar.*" })
        {
            ErrorAssert.Valid(ValidateSni(flavor, sni));
        }
    }

    [Theory(DisplayName = "rejects invalid wildcard")]
    [MemberData(nameof(RoutesFixture.AtcFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_invalid_wildcard(RouterFlavor flavor)
    {
        foreach (var sni in new[] { "foo.*.test", "foo*.test" })
        {
            ErrorAssert.Equal("""{"snis": ["wildcard must be leftmost or rightmost character"]}""", ValidateSni(flavor, sni));
        }
    }

    private static ValidationResult ValidateSni(RouterFlavor flavor, string sni) =>
        RoutesFixture.InsertAndValidate(flavor, $$"""{"protocols": ["https"], "snis": ["{{sni}}"], "service": {"id": "{{RoutesFixture.ServiceId}}"} }""");

    private static ValidationResult Validate(RouterFlavor flavor, string fields) => RoutesFixture.InsertAndValidate(flavor, $$"""
        { "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "service": {"id": "{{RoutesFixture.AnotherUuid}}"}, {{fields}} }
        """);

    private static void AssertValid(RouterFlavor flavor, string fields)
    {
        var routes = RoutesFixture.Routes(flavor);
        var route = EntityTestSchemas.Insert(routes, $$"""
            { "id": "{{RoutesFixture.AValidUuid}}", "name": "my_route", "service": {"id": "{{RoutesFixture.AnotherUuid}}"}, {{fields}} }
            """);

        Assert.True(JsonNode.DeepEquals(route["created_at"], route["updated_at"]));
        ErrorAssert.Valid(routes.Validate(route));
    }
}

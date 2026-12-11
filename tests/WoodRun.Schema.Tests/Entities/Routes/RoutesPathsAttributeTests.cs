using WoodRun.Core;

namespace WoodRun.Schema.Tests.Entities.Routes;

public sealed class RoutesPathsAttributeTests
{
    [Theory(DisplayName = "must be a string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_string(RouterFlavor flavor) =>
        Assert.Equal("expected a string", PathError(flavor, JsonValue.Create(false)));

    [Theory(DisplayName = "must be a non-empty string")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_be_a_non_empty_string(RouterFlavor flavor) =>
        Assert.Equal("length must be at least 1", PathError(flavor, JsonValue.Create("")));

    [Theory(DisplayName = "must start with /")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_start_with_slash(RouterFlavor flavor) =>
        Assert.Equal("should start with: / (fixed path) or ~/ (regex path)", PathError(flavor, JsonValue.Create("foo")));

    [Theory(DisplayName = "must not have empty segments (/foo//bar)")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_not_have_empty_segments(RouterFlavor flavor)
    {
        var result = RoutesFixture.Validate(flavor, """{"paths": ["/foo//bar", "/foo/bar//", "//foo/bar"], "protocols": ["http"]}""");

        var paths = result.Errors!.GetTree("paths")!;
        Assert.Equal("must not have empty segments", paths.GetMessage(1));
        Assert.Equal("must not have empty segments", paths.GetMessage(2));
        Assert.Equal("must not have empty segments", paths.GetMessage(3));
    }

    [Theory(DisplayName = "must dry-run values that are considered regexes")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Must_dry_run_values_that_are_considered_regexes(RouterFlavor flavor) =>
        Assert.Equal(
            "invalid regex: '/users/(foo/profile' (PCRE returned: pcre2_compile() failed: missing closing parenthesis in \"/users/(foo/profile\")",
            PathError(flavor, JsonValue.Create("~/users/(foo/profile")));

    [Theory(DisplayName = "rejects badly percent-encoded values")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Rejects_badly_percent_encoded_values(RouterFlavor flavor)
    {
        string[] paths = ["/some%2words", "/some%0Xwords", "/some%2Gwords", "/some%20words%", "/some%20words%a", "/some%20words%ax"];
        string[] fragments = ["%2w", "%0X", "%2G", "%", "%a", "%ax"];

        for (var index = 0; index < paths.Length; index++)
        {
            Assert.Contains("invalid url-encoded value: '" + fragments[index] + "'", PathError(flavor, JsonValue.Create(paths[index])), StringComparison.Ordinal);
        }
    }

    [Theory(DisplayName = "accepts an apex '/'")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_an_apex_slash(RouterFlavor flavor) => AssertAccepted(flavor, "/");

    [Theory(DisplayName = "accepts unreserved characters from RFC 3986")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_unreserved_characters_from_rfc_3986(RouterFlavor flavor) => AssertAccepted(flavor, "/abcd~user~2");

    [Fact(DisplayName = "accepts properly percent-encoded values", Skip = "the path holds raw bytes that are not valid UTF-8, which a JSON string cannot carry; the reference gateway runs it only for the traditional flavor")]
    public void Accepts_properly_percent_encoded_values()
    {
    }

    [Theory(DisplayName = "accepts trailing slash")]
    [MemberData(nameof(RoutesFixture.AllFlavors), MemberType = typeof(RoutesFixture))]
    public void Accepts_trailing_slash(RouterFlavor flavor) => AssertAccepted(flavor, "/ovo/");

    private static void AssertAccepted(RouterFlavor flavor, string path) =>
        ErrorAssert.Valid(RoutesFixture.InsertAndValidate(flavor, RoutesFixture.HttpRoute("paths", new JsonArray(path))));

    private static string? PathError(RouterFlavor flavor, JsonNode path)
    {
        var result = RoutesFixture.Validate(flavor, new JsonObject { ["paths"] = new JsonArray(path), ["protocols"] = new JsonArray("http") });
        return result.Errors?.GetTree("paths")?.GetMessage(1);
    }
}

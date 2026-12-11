namespace WoodRun.Schema.Tests.Entities.Services;

public sealed class ServicesPathAttributeTests
{
    [Fact(DisplayName = "must be a string")]
    public void Must_be_a_string() =>
        Assert.Equal("expected a string", ServicesFixture.Validate("""{"path": false}""").Errors!.GetMessage("path"));

    [Fact(DisplayName = "must be a non-empty string")]
    public void Must_be_a_non_empty_string() =>
        Assert.Equal("length must be at least 1", ServicesFixture.Validate("""{"path": ""}""").Errors!.GetMessage("path"));

    [Fact(DisplayName = "must start with /")]
    public void Must_start_with_slash() =>
        Assert.Equal("should start with: /", ServicesFixture.Validate("""{"path": "foo"}""").Errors!.GetMessage("path"));

    [Fact(DisplayName = "must not have empty segments (/foo//bar)")]
    public void Must_not_have_empty_segments()
    {
        foreach (var path in new[] { "/foo//bar", "/foo/bar//", "//foo/bar" })
        {
            var result = ServicesFixture.Validate(new JsonObject { ["path"] = path });
            Assert.Equal("must not have empty segments", result.Errors!.GetMessage("path"));
        }
    }

    [Fact(DisplayName = "rejects regular expressions & other non-rfc 3986 chars")]
    public void Rejects_regular_expressions_and_other_non_rfc_3986_chars()
    {
        foreach (var path in new[] { "/users/|foo/profile", "/users/(this|foo/profile)" })
        {
            var result = ServicesFixture.Validate(new JsonObject { ["path"] = path });
            Assert.Equal(
                "invalid path: '" + path + "' (characters outside of the reserved list of RFC 3986 found)",
                result.Errors!.GetMessage("path"));
        }
    }

    [Fact(DisplayName = "accepts \"sub-delims\" characters from RFC 3986 (#6125)")]
    public void Accepts_sub_delims_characters_from_rfc_3986() =>
        ErrorAssert.Valid(ServicesFixture.Validate(ServicesFixture.Service("example.com", "/hello/path$with$!&'()*+,;=stuff")));

    [Fact(DisplayName = "rejects badly percent-encoded values")]
    public void Rejects_badly_percent_encoded_values()
    {
        string[] paths = ["/some%2words", "/some%0Xwords", "/some%2Gwords", "/some%20words%", "/some%20words%a", "/some%20words%ax"];
        string[] fragments = ["%2w", "%0X", "%2G", "%", "%a", "%ax"];

        for (var index = 0; index < paths.Length; index++)
        {
            var result = ServicesFixture.Validate(new JsonObject { ["path"] = paths[index] });
            Assert.Contains("invalid url-encoded value: '" + fragments[index] + "'", result.Errors!.GetMessage("path"), StringComparison.Ordinal);
        }
    }

    [Fact(DisplayName = "accepts an apex '/'")]
    public void Accepts_an_apex_slash() => ErrorAssert.Valid(ServicesFixture.Validate(ServicesFixture.Service("example.com", "/")));

    [Fact(DisplayName = "accepts unreserved characters from RFC 3986")]
    public void Accepts_unreserved_characters_from_rfc_3986() =>
        ErrorAssert.Valid(ServicesFixture.Validate(ServicesFixture.Service("example.com", "/abcd~user~2")));

    [Fact(DisplayName = "accepts properly percent-encoded values")]
    public void Accepts_properly_percent_encoded_values() =>
        ErrorAssert.Valid(ServicesFixture.Validate(ServicesFixture.Service("example.com", "/abcd%aa%10%ff%AA%FF")));

    [Fact(DisplayName = "accepts trailing slash")]
    public void Accepts_trailing_slash() => ErrorAssert.Valid(ServicesFixture.Validate(ServicesFixture.Service("example.com", "/ovo/")));
}

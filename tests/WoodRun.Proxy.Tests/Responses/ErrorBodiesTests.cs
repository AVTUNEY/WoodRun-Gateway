using WoodRun.Proxy.Responses;

namespace WoodRun.Proxy.Tests.Responses;

public sealed class ErrorBodiesTests
{
    [Fact]
    public void Json_template_matches_the_reference_layout() =>
        Assert.Equal("{\n  \"message\":\"no Route matched with those values\",\n  \"request_id\":\"abc\"\n}", ErrorTemplates.Render(MimeTypes.Json, "no Route matched with those values", "abc"));

    [Fact]
    public void Plain_template_has_request_id_line() =>
        Assert.Equal("Bad request\nrequest_id: abc\n", ErrorTemplates.Render(MimeTypes.Plain, "Bad request", "abc"));

    [Theory]
    [InlineData(404, "Not found")]
    [InlineData(502, "An invalid response was received from the upstream server")]
    [InlineData(599, "The upstream server responded with 599")]
    public void Default_messages_follow_the_status(int status, string expected) => Assert.Equal(expected, HttpErrorMessages.For(status));

    [Fact]
    public void Redirect_page_has_the_reference_length()
    {
        var page = NginxPages.For(301);

        Assert.NotNull(page);
        Assert.Equal(134, page.Length);
        Assert.StartsWith("<html>\r\n<head><title>301 Moved Permanently</title></head>", page, StringComparison.Ordinal);
    }
}

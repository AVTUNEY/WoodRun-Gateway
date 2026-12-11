using WoodRun.Proxy.Responses;

namespace WoodRun.Proxy.Tests.Responses;

public sealed class ResponseTypesTests
{
    [Theory]
    [InlineData(null, MimeTypes.Json)]
    [InlineData("text/html", MimeTypes.Html)]
    [InlineData("application/xml;q=0.9, text/plain;q=0.5", MimeTypes.Xml)]
    [InlineData("text/plain;q=0.2, application/xml;q=0.8", MimeTypes.Xml)]
    [InlineData("text/*", MimeTypes.Plain)]
    [InlineData("*/*", MimeTypes.Json)]
    [InlineData("image/png", MimeTypes.Json)]
    [InlineData("TEXT/HTML", MimeTypes.Json)]
    [InlineData("text/html;q=0.5, image/png", MimeTypes.Json)]
    [InlineData("garbage", MimeTypes.Json)]
    [InlineData("text/html;q=0, application/xml", MimeTypes.Xml)]
    public void Picks_the_highest_quality_known_type(string? accept, string expected) =>
        Assert.Equal(expected, ResponseTypes.ForAccept(accept));
}

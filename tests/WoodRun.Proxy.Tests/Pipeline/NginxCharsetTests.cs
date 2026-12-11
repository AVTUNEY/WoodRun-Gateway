using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Tests.Pipeline;

public sealed class NginxCharsetTests
{
    [Theory]
    [InlineData(200, "text/html", "text/html; charset=UTF-8")]
    [InlineData(307, "text/html", "text/html; charset=UTF-8")]
    [InlineData(200, "text/html; charset=iso-8859-1", "text/html; charset=iso-8859-1")]
    [InlineData(200, "application/json", "application/json")]
    [InlineData(301, "text/html", "text/html")]
    [InlineData(302, "text/html", "text/html")]
    public void Appends_the_charset_like_nginx(int status, string contentType, string expected)
    {
        var response = new DefaultHttpContext().Response;
        response.StatusCode = status;
        response.ContentType = contentType;

        NginxCharset.Apply(response, "UTF-8");

        Assert.Equal(expected, response.ContentType);
    }
}

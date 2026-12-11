using System.Collections.Frozen;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Pipeline;

internal static class NginxCharset
{
    private const string CharsetSuffix = "; charset=";

    private static readonly FrozenSet<string> _types = new[]
    {
        "text/html", "text/xml", "text/plain", "text/vnd.wap.wml", "application/javascript", "application/rss+xml",
    }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public static void Apply(HttpResponse response, string? charset)
    {
        if (charset is not null && !IsRedirect(response.StatusCode) && response.ContentType is { Length: > 0 } contentType
            && !contentType.Contains(';', StringComparison.Ordinal) && _types.Contains(contentType.Trim()))
        {
            response.ContentType = contentType + CharsetSuffix + charset;
        }
    }

    private static bool IsRedirect(int status) => status is StatusCodes.Status301MovedPermanently or StatusCodes.Status302Found;
}

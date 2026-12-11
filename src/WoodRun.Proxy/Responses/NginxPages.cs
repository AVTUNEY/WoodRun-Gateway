using System.Collections.Frozen;
using System.Globalization;

namespace WoodRun.Proxy.Responses;

internal static class NginxPages
{
    public const string ContentType = "text/html";

    private const string Tail = "</body>\r\n</html>\r\n";

    private static readonly FrozenDictionary<int, string> _titles = new Dictionary<int, string>
    {
        [301] = "Moved Permanently",
        [302] = "Found",
        [303] = "See Other",
        [307] = "Temporary Redirect",
        [308] = "Permanent Redirect",
        [400] = "Bad Request",
        [401] = "Authorization Required",
        [403] = "Forbidden",
        [404] = "Not Found",
        [405] = "Not Allowed",
        [408] = "Request Time-out",
        [413] = "Request Entity Too Large",
        [414] = "Request-URI Too Large",
        [429] = "Too Many Requests",
        [500] = "Internal Server Error",
        [502] = "Bad Gateway",
        [503] = "Service Temporarily Unavailable",
        [504] = "Gateway Time-out",
    }.ToFrozenDictionary();

    public static string? For(int status)
    {
        if (!_titles.TryGetValue(status, out var title))
        {
            return null;
        }

        var heading = string.Create(CultureInfo.InvariantCulture, $"{status} {title}");
        return $"<html>\r\n<head><title>{heading}</title></head>\r\n<body>\r\n<center><h1>{heading}</h1></center>\r\n{Tail}";
    }
}

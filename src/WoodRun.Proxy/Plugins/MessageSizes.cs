using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Plugins;

internal static class MessageSizes
{
    private const int StatusLineSize = 17;
    private const int RequestLineSeparators = 4;
    private const int HeaderSeparators = 4;
    private const int BlankLine = 2;

    public static long Request(HttpRequest request) =>
        request.Method.Length + request.Path.Value!.Length + request.QueryString.Value!.Length + request.Protocol.Length + RequestLineSeparators
        + Headers(request.Headers) + BlankLine + (request.ContentLength ?? 0);

    public static long Response(HttpResponse response) =>
        StatusLineSize + Headers(response.Headers) + BlankLine + (response.ContentLength ?? 0);

    private static long Headers(IHeaderDictionary headers)
    {
        var size = 0L;
        foreach (var header in headers)
        {
            foreach (var value in header.Value)
            {
                size += header.Key.Length + HeaderSeparators + (value?.Length ?? 0);
            }
        }

        return size;
    }
}

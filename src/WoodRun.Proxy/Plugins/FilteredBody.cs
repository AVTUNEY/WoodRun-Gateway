using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Plugins;

internal static class FilteredBody
{
    public static async Task WriteAsync(HttpResponse response, HttpResponseMessage upstream, PluginRun plugins, CancellationToken cancellationToken)
    {
        var body = await upstream.Content.ReadAsByteArrayAsync(cancellationToken);
        plugins.Context.UpstreamTrailers = upstream.TrailingHeaders;
        await WriteAsync(response, body, plugins, cancellationToken);
    }

    public static async Task WriteAsync(HttpResponse response, byte[] body, PluginRun plugins, CancellationToken cancellationToken)
    {
        var filtered = plugins.HasBodyFilters ? plugins.FilterBody(body) : body;
        if (response.ContentLength is { } length && length != filtered.Length)
        {
            response.ContentLength = null;
        }

        if (filtered.Length > 0)
        {
            await response.Body.WriteAsync(filtered, cancellationToken);
        }
    }
}

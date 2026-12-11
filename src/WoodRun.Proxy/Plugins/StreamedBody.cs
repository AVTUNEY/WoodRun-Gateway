using System.Buffers;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Proxy.Plugins;

internal static class StreamedBody
{
    private const int ChunkSize = 16384;

    public static async Task WriteAsync(HttpResponse response, HttpResponseMessage upstream, PluginRun plugins, CancellationToken cancellationToken)
    {
        response.ContentLength = null;
        var filters = plugins.StartStreamingBody();
        var buffer = ArrayPool<byte>.Shared.Rent(ChunkSize);
        try
        {
            await using var stream = await upstream.Content.ReadAsStreamAsync(cancellationToken);
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(0, ChunkSize), cancellationToken)) > 0)
            {
                await WriteChunkAsync(response, filters.Filter(buffer.AsMemory(0, read), isLast: false), cancellationToken);
            }

            plugins.Context.UpstreamTrailers = upstream.TrailingHeaders;
            await WriteChunkAsync(response, filters.Filter(ReadOnlyMemory<byte>.Empty, isLast: true), cancellationToken);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static async ValueTask WriteChunkAsync(HttpResponse response, ReadOnlyMemory<byte> chunk, CancellationToken cancellationToken)
    {
        if (chunk.Length == 0)
        {
            return;
        }

        await response.Body.WriteAsync(chunk, cancellationToken);
        await response.Body.FlushAsync(cancellationToken);
    }
}

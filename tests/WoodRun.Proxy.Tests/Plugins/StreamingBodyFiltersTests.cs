using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using WoodRun.Core.Snapshots;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Proxy.Plugins;

namespace WoodRun.Proxy.Tests.Plugins;

public sealed class StreamingBodyFiltersTests
{
    [Fact]
    public void Streaming_filters_see_each_chunk_and_buffered_filters_the_whole_body()
    {
        var filters = Filters(new PluginStep<IBodyFilterPhase>("brackets", new BracketFilter()), new PluginStep<IBodyFilterPhase>("upper", new UpperFilter()));

        var first = filters.Filter("ab"u8.ToArray(), isLast: false);
        var second = filters.Filter("cd"u8.ToArray(), isLast: false);
        var last = filters.Filter(ReadOnlyMemory<byte>.Empty, isLast: true);

        Assert.True(first.IsEmpty);
        Assert.True(second.IsEmpty);
        Assert.Equal("[AB][CD][]END", Encoding.UTF8.GetString(last.Span));
    }

    [Fact]
    public void Buffered_filters_before_streaming_filters_release_the_body_at_the_end()
    {
        var filters = Filters(new PluginStep<IBodyFilterPhase>("upper", new UpperFilter()), new PluginStep<IBodyFilterPhase>("brackets", new BracketFilter()));

        var first = filters.Filter("ab"u8.ToArray(), isLast: false);
        var last = filters.Filter("cd"u8.ToArray(), isLast: true);

        Assert.Equal("[]", Encoding.UTF8.GetString(first.Span));
        Assert.Equal("[ABCD]END", Encoding.UTF8.GetString(last.Span));
    }

    [Fact]
    public void Phase_lists_know_when_a_streaming_filter_is_collected()
    {
        var streaming = new PhaseLists([], [], [new("brackets", new BracketFilter())], []);
        var buffered = new PhaseLists([], [], [new("upper", new UpperFilter())], []);

        Assert.True(streaming.HasStreamingBodyFilter);
        Assert.False(buffered.HasStreamingBodyFilter);
    }

    private static StreamingBodyFilters Filters(params PluginStep<IBodyFilterPhase>[] steps) =>
        new(new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "request", null), steps, NullLogger.Instance);

    private sealed class BracketFilter : IStreamingBodyFilterPhase
    {
        public ReadOnlyMemory<byte> FilterChunk(PluginContext context, ReadOnlyMemory<byte> chunk, bool isLast)
        {
            var text = string.Concat("[", Encoding.UTF8.GetString(chunk.Span), "]", isLast ? "END" : "");
            return Encoding.UTF8.GetBytes(text);
        }

        public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body) => FilterChunk(context, body, isLast: true);
    }

    private sealed class UpperFilter : IBodyFilterPhase
    {
        public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body) =>
            Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(body.Span).ToUpperInvariant());
    }
}

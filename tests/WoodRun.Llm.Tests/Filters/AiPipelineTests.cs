using Microsoft.AspNetCore.Http;
using WoodRun.Core.Snapshots;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Llm.Tests.Filters;

public sealed class AiPipelineTests
{
    private static readonly LlmServices _services = new(PluginServices.Default);

    [Fact]
    public void Builder_rejects_filters_that_do_not_fit_their_stage() =>
        Assert.Throws<ArgumentException>(() => new AiPipelineBuilder("test").Enable(new ResponseOnlyFilter()));

    [Fact]
    public void Handler_declares_a_body_filter_only_with_streaming_filters()
    {
        var journal = new List<string>();
        var withStreaming = new AiPipelineBuilder("a").Enable(new RecordingFilter("chunks", AiStage.Streaming, journal)).Build();
        var withoutStreaming = new AiPipelineBuilder("b").Enable(new RecordingFilter("access", AiStage.RequestIntrospection, journal)).Build();

        Assert.IsAssignableFrom<IStreamingBodyFilterPhase>(AiPlugins.CreateHandler(withStreaming, Config("a"), _services));
        Assert.IsNotAssignableFrom<IBodyFilterPhase>(AiPlugins.CreateHandler(withoutStreaming, Config("b"), _services));
    }

    [Fact]
    public async Task Filters_run_once_per_request_across_plugins_except_streaming()
    {
        var journal = new List<string>();
        var shared = new RecordingFilter("parse", AiStage.RequestIntrospection, journal);
        var first = Runner(new AiPipelineBuilder("first").Enable(shared).Enable(new RecordingFilter("chunks", AiStage.Streaming, journal)).Build());
        var second = Runner(new AiPipelineBuilder("second").Enable(shared).Build());
        var context = new PluginContext(new DefaultHttpContext(), ConfigSnapshot.Empty, "request", null);

        await first.AccessAsync(context);
        await second.AccessAsync(context);
        first.FilterChunk(context, "a"u8.ToArray(), isLast: false);
        first.FilterChunk(context, "b"u8.ToArray(), isLast: true);

        Assert.Equal(["parse", "chunks", "chunks"], journal);
    }

    [Fact]
    public async Task A_failing_request_filter_stops_its_stage_and_ends_the_request()
    {
        var journal = new List<string>();
        var pipeline = new AiPipelineBuilder("test")
            .Enable(new RecordingFilter("broken", AiStage.RequestIntrospection, journal, "boom"))
            .Enable(new RecordingFilter("skipped", AiStage.RequestIntrospection, journal))
            .Enable(new RecordingFilter("next-stage", AiStage.RequestTransformation, journal))
            .Build();
        var http = new DefaultHttpContext();
        var context = new PluginContext(http, ConfigSnapshot.Empty, "request", null);

        await Runner(pipeline).AccessAsync(context);

        Assert.Equal(["broken", "next-stage"], journal);
    }

    private static AiPhaseRunner Runner(AiPipeline pipeline) => new(pipeline, Config(pipeline.PluginName), _services, default);

    private static AiPluginConfig Config(string name) => new() { PluginName = name, PluginId = name };

    private sealed class ResponseOnlyFilter : IAiResponseFilter
    {
        public string Name => "response-only";

        public AiStage Stage => AiStage.RequestIntrospection;

        public AiFilterResult Run(AiFilterContext context) => AiFilterResult.Ok;
    }
}

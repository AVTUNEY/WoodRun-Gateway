using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiProxy;

internal static class AiProxyPlugin
{
    public static AiPipeline Pipeline { get; } = new AiPipelineBuilder(AiProxySchema.Name)
        .Enable(ParseRequestFilter.Instance)
        .Enable(NormalizeRequestFilter.Instance)
        .Enable(EnableBufferingFilter.Instance)
        .Enable(NormalizeResponseHeaderFilter.Instance)
        .Enable(ParseSseChunkFilter.Instance)
        .Enable(NormalizeSseChunkFilter.Instance)
        .Enable(ParseJsonResponseFilter.Instance)
        .Enable(NormalizeJsonResponseFilter.Instance)
        .Enable(SerializeAnalyticsFilter.Instance)
        .Build();

    public static IPluginHandler Create(AiPluginConfig config, LlmServices services) => AiPlugins.CreateHandler(Pipeline, config, services);
}

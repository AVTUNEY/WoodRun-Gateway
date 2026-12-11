using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiRequestTransformer;

internal static class AiRequestTransformerPlugin
{
    public static AiPipeline Pipeline(AiTransformerSettings settings) => new AiPipelineBuilder(AiRequestTransformerSchema.Name)
        .Enable(EnableBufferingFilter.Instance)
        .Enable(new TransformRequestFilter(settings))
        .Build();

    public static IPluginHandler Create(AiTransformerSettings settings, AiPluginConfig config, LlmServices services) =>
        AiPlugins.CreateHandler(Pipeline(settings), config, services);
}

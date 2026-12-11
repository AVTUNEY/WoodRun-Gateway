using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal static class AiResponseTransformerPlugin
{
    public static AiPipeline Pipeline(AiTransformerSettings settings, bool parseInstructions) => new AiPipelineBuilder(AiResponseTransformerSchema.Name)
        .Enable(EnableBufferingFilter.Instance)
        .Enable(new TransformResponseFilter(settings, parseInstructions))
        .Build();

    public static IPluginHandler Create(AiTransformerSettings settings, bool parseInstructions, AiPluginConfig config, LlmServices services) =>
        AiPlugins.CreateHandler(Pipeline(settings, parseInstructions), config, services);
}

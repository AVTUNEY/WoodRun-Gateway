using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal static class AiPromptTemplatePlugin
{
    public static AiPipeline Pipeline(AiPromptTemplateConfig template) => new AiPipelineBuilder(AiPromptTemplateSchema.Name)
        .Enable(new RenderPromptTemplateFilter(template))
        .Build();

    public static IPluginHandler Create(AiPromptTemplateConfig template, AiPluginConfig config, LlmServices services) =>
        AiPlugins.CreateHandler(Pipeline(template), config, services);
}

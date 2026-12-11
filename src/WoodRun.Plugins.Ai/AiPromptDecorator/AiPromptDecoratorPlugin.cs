using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal static class AiPromptDecoratorPlugin
{
    public static AiPipeline Pipeline(AiPromptDecoratorConfig decorator) => new AiPipelineBuilder(AiPromptDecoratorSchema.Name)
        .Enable(ParseRequestFilter.Instance)
        .Enable(new DecoratePromptFilter(decorator.Prompts))
        .Build();

    public static IPluginHandler Create(AiPromptDecoratorConfig decorator, AiPluginConfig config, LlmServices services) =>
        AiPlugins.CreateHandler(Pipeline(decorator), config, services);
}

using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal static class AiPromptGuardPlugin
{
    public static AiPipeline Pipeline(AiPromptGuardRules rules) => new AiPipelineBuilder(AiPromptGuardSchema.Name)
        .Enable(ParseRequestFilter.Instance)
        .Enable(new GuardPromptFilter(rules))
        .Build();

    public static IPluginHandler Create(AiPromptGuardRules rules, AiPluginConfig config, LlmServices services) =>
        AiPlugins.CreateHandler(Pipeline(rules), config, services);
}

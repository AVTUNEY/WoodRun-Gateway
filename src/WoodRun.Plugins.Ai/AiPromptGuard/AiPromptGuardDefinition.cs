using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

public sealed class AiPromptGuardDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiPromptGuardSchema.Name;

    public int Priority => 771;

    public SchemaDefinition Schema => AiPromptGuardSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var guard = setup.ReadConfig(AiJsonContext.Default.AiPromptGuardConfig);
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            MaxRequestBodySize = guard.MaxRequestBodySize,
            LlmFormat = guard.LlmFormat,
        };
        return AiPromptGuardPlugin.Create(AiPromptGuardRules.Create(guard), config, _llm);
    }
}

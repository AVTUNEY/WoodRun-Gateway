using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

public sealed class AiPromptTemplateDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiPromptTemplateSchema.Name;

    public int Priority => 773;

    public SchemaDefinition Schema => AiPromptTemplateSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var template = setup.ReadConfig(AiJsonContext.Default.AiPromptTemplateConfig);
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            MaxRequestBodySize = template.MaxRequestBodySize,
        };
        return AiPromptTemplatePlugin.Create(template, config, _llm);
    }
}

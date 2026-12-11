using System.Text.Json;
using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiRequestTransformer;

public sealed class AiRequestTransformerDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiRequestTransformerSchema.Name;

    public int Priority => 777;

    public SchemaDefinition Schema => AiRequestTransformerSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var transformer = setup.ReadConfig(AiJsonContext.Default.AiRequestTransformerConfig);
        var llm = setup.Instance.Config["llm"].Deserialize(LlmConfig.JsonTypeInfo) ?? new LlmConfig();
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            Llm = llm,
            MaxRequestBodySize = transformer.MaxRequestBodySize,
        };
        return AiRequestTransformerPlugin.Create(AiTransformerSettings.Create(transformer, llm), config, _llm);
    }
}

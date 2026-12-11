using System.Text.Json;
using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

public sealed class AiResponseTransformerDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiResponseTransformerSchema.Name;

    public int Priority => 768;

    public SchemaDefinition Schema => AiResponseTransformerSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var transformer = setup.ReadConfig(AiJsonContext.Default.AiResponseTransformerConfig);
        var llm = setup.Instance.Config["llm"].Deserialize(LlmConfig.JsonTypeInfo) ?? new LlmConfig();
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            Llm = llm,
            MaxRequestBodySize = transformer.MaxRequestBodySize,
        };
        return AiResponseTransformerPlugin.Create(AiTransformerSettings.Create(transformer, llm), transformer.ParseLlmResponseJsonInstructions, config, _llm);
    }
}

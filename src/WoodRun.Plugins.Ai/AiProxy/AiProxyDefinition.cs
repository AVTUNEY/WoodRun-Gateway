using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiProxy;

public sealed class AiProxyDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiProxySchema.Name;

    public int Priority => 770;

    public SchemaDefinition Schema => AiProxySchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var proxy = setup.ReadConfig(AiJsonContext.Default.AiProxyConfig);
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            Llm = setup.ReadConfig(LlmConfig.JsonTypeInfo),
            MaxRequestBodySize = proxy.MaxRequestBodySize,
            LlmFormat = proxy.LlmFormat,
            ResponseStreaming = proxy.ResponseStreaming,
            ModelNameHeader = proxy.ModelNameHeader,
        };
        return AiProxyPlugin.Create(config, _llm);
    }
}

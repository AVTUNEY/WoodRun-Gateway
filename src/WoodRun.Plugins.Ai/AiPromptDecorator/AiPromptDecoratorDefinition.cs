using WoodRun.Llm;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

public sealed class AiPromptDecoratorDefinition(PluginServices services) : IPluginDefinition
{
    private readonly LlmServices _llm = new(services);

    public string Name => AiPromptDecoratorSchema.Name;

    public int Priority => 772;

    public SchemaDefinition Schema => AiPromptDecoratorSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var decorator = setup.ReadConfig(AiJsonContext.Default.AiPromptDecoratorConfig);
        var config = new AiPluginConfig
        {
            PluginName = Name,
            PluginId = setup.Instance.Id,
            MaxRequestBodySize = decorator.MaxRequestBodySize,
            LlmFormat = decorator.LlmFormat,
        };
        return AiPromptDecoratorPlugin.Create(decorator, config, _llm);
    }
}

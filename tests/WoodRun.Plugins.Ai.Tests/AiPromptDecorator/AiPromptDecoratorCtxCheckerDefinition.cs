using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

internal sealed class AiPromptDecoratorCtxCheckerDefinition : IPluginDefinition
{
    public const string PluginName = "ctx-checker-last";

    public string Name => PluginName;

    public int Priority => 0;

    public SchemaDefinition Schema { get; } = new()
    {
        Name = PluginName,
        Fields =
        [
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields = [new FieldDefinition { Name = "ctx_check_field", Type = FieldType.String }],
            },
        ],
    };

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup) => new AiPromptDecoratorCtxChecker();
}

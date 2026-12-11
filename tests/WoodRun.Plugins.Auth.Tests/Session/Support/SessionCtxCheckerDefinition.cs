using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Auth.Tests.Session.Support;

internal sealed class SessionCtxCheckerDefinition : IPluginDefinition
{
    public string Name => "ctx-checker";

    public int Priority => 1000;

    public SchemaDefinition Schema { get; } = new()
    {
        Name = "ctx-checker",
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Required = true,
                Fields =
                [
                    new FieldDefinition { Name = "ctx_kind", Type = FieldType.String, Default = "ngx.ctx" },
                    new FieldDefinition { Name = "ctx_set_field", Type = FieldType.String },
                    new FieldDefinition { Name = "ctx_set_array", Type = FieldType.Array, Elements = new FieldDefinition { Type = FieldType.String } },
                ],
            },
        ],
    };

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.Instance.Config;
        var field = config["ctx_set_field"]!.GetValue<string>();
        var values = config["ctx_set_array"]!.AsArray().Select(static value => value!.GetValue<string>()).ToList();
        return new SessionCtxCheckerPlugin(field, values);
    }
}

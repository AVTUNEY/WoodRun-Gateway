using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.Acl;

public sealed class AclDefinition : IPluginDefinition
{
    public string Name => AclSchema.Name;

    public int Priority => 950;

    public SchemaDefinition Schema => AclSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [AclsSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var groups = setup.Shared(AclsSchema.Name, ConsumerGroups.Build);
        return new AclPlugin(setup.ReadConfig(AuthJsonContext.Default.AclConfig), groups);
    }
}

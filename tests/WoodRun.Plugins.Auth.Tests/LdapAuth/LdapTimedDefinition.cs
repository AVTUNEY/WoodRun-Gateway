using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Auth.LdapAuth;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed class LdapTimedDefinition(TimeProvider time) : IPluginDefinition
{
    private readonly SharedPluginData _shared = new();

    public LdapAuthDefinition Inner { get; } = new();

    public string Name => Inner.Name;

    public int Priority => Inner.Priority;

    public SchemaDefinition Schema => Inner.Schema;

    public IReadOnlyList<SchemaDefinition> Entities => Inner.Entities;

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var services = setup.Services with { TimeProvider = time };
        return Inner.Create(new PluginSetup(setup.Instance, setup.Snapshot, services, _shared));
    }
}

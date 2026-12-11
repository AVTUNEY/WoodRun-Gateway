using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.HmacAuth;

public sealed class HmacAuthDefinition : IPluginDefinition
{
    public string Name => HmacAuthSchema.Name;

    public int Priority => 1030;

    public SchemaDefinition Schema => HmacAuthSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [HmacAuthCredentialsSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var credentials = setup.Shared(HmacAuthCredentialsSchema.Name, HmacAuthCredentials.Build);
        return new HmacAuthPlugin(setup.ReadConfig(AuthJsonContext.Default.HmacAuthConfig), credentials, setup.Services.TimeProvider);
    }
}

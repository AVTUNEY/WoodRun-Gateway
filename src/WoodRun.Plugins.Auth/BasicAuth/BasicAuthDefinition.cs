using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.BasicAuth;

public sealed class BasicAuthDefinition : IPluginDefinition
{
    public string Name => BasicAuthSchema.Name;

    public int Priority => 1100;

    public SchemaDefinition Schema => BasicAuthSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [BasicAuthCredentialsSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var credentials = setup.Shared(BasicAuthCredentialsSchema.Name, static snapshot =>
            CredentialIndex.Build(snapshot, BasicAuthCredentialsSchema.Name, BasicAuthCredentialsSchema.UsernameField));
        return new BasicAuthPlugin(setup.ReadConfig(AuthJsonContext.Default.BasicAuthConfig), credentials);
    }
}

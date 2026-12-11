using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.KeyAuth;

public sealed class KeyAuthDefinition : IPluginDefinition
{
    public string Name => KeyAuthSchema.Name;

    public int Priority => 1250;

    public SchemaDefinition Schema => KeyAuthSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [KeyAuthCredentialsSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var credentials = setup.Shared(KeyAuthCredentialsSchema.Name, static snapshot =>
            CredentialIndex.Build(snapshot, KeyAuthCredentialsSchema.Name, KeyAuthCredentialsSchema.KeyField));
        return new KeyAuthPlugin(setup.ReadConfig(AuthJsonContext.Default.KeyAuthConfig), credentials);
    }
}

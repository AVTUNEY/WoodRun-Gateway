using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.Jwt;

public sealed class JwtDefinition : IPluginDefinition
{
    public string Name => JwtSchema.Name;

    public int Priority => 1450;

    public SchemaDefinition Schema => JwtSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [JwtSecretsSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var secrets = setup.Shared(JwtSecretsSchema.Name, JwtSecrets.Build);
        return new JwtPlugin(setup.ReadConfig(AuthJsonContext.Default.JwtConfig), secrets, setup.Services.TimeProvider);
    }
}

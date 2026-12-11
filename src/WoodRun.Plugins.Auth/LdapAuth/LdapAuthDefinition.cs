using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.LdapAuth;

public sealed class LdapAuthDefinition : IPluginDefinition
{
    private readonly LdapClient _client = new();
    private LdapConnectionPool? _pool;

    internal LdapAuthCache? Cache { get; private set; }

    public string Name => LdapAuthSchema.Name;

    public int Priority => 1200;

    public SchemaDefinition Schema => LdapAuthSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities => [];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var time = setup.Services.TimeProvider;
        var pool = LazyInitializer.EnsureInitialized(ref _pool, () => new LdapConnectionPool(time));
        var cache = setup.Shared(Name, _ => new LdapAuthCache(time));
        Cache = cache;
        var config = setup.ReadConfig(AuthJsonContext.Default.LdapAuthConfig);
        var logger = setup.Services.LoggerFactory.CreateLogger(Name);
        var authenticator = new LdapAuthenticator(config, pool, _client, setup.Services, logger);
        return new LdapAuthPlugin(config, new LdapAuthVerifier(config, cache, authenticator, logger));
    }
}

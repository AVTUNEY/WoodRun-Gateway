using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Consumers;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.Session;

public sealed class SessionDefinition(PluginServices services) : IPluginDefinition
{
    private const string LogCategory = "woodrun.plugins.session";

    public SessionDefinition()
        : this(PluginServices.Default)
    {
    }

    public string Name => SessionSchema.Name;

    public int Priority => 1900;

    public SchemaDefinition Schema => SessionSchema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } = [SessionsSchema.Definition, SessionMetadatasSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(AuthJsonContext.Default.SessionConfig);
        var settings = new SessionSettings(config);
        var logger = services.LoggerFactory.CreateLogger(LogCategory);
        var storage = settings.UsesStorage ? new SessionDatabaseStorage(services.Sessions, Declared(setup), logger) : null;
        return new SessionPlugin(config, settings, storage, services.TimeProvider, logger);
    }

    private static CredentialIndex Declared(PluginSetup setup) =>
        setup.Shared(SessionsSchema.Name, static snapshot => CredentialIndex.Build(snapshot, SessionsSchema.Name, SessionsSchema.SessionIdField));
}

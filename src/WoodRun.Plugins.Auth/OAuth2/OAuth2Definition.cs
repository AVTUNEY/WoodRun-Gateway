using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Plugins;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.OAuth2;

public sealed class OAuth2Definition : IPluginDefinition
{
    private const string LogCategory = "woodrun.oauth2";

    public string Name => OAuth2Schema.Name;

    public int Priority => 1400;

    public SchemaDefinition Schema => OAuth2Schema.Definition;

    public IReadOnlyList<SchemaDefinition> Entities { get; } =
        [OAuth2CredentialsSchema.Definition, OAuth2AuthorizationCodesSchema.Definition, OAuth2TokensSchema.Definition];

    public IPluginHandler Create(PluginSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var config = setup.ReadConfig(AuthJsonContext.Default.OAuth2Config);
        var services = setup.Services;
        var logger = services.LoggerFactory.CreateLogger(LogCategory);
        var index = setup.Shared(OAuth2Index.SharedKey, OAuth2Index.Build);
        var store = new OAuth2Store(index, services.Storage, services.TimeProvider);
        var https = new OAuth2Https(services.TrustedIps, config.AcceptHttpIfAlreadyTerminated);
        var issuer = new OAuth2TokenIssuer(config, services.TimeProvider);
        var pluginId = setup.Instance.Id;
        var grants = new OAuth2Grants(config, issuer, new OAuth2CodeExchange(config, issuer, pluginId), new OAuth2RefreshExchange(config, issuer));
        var endpoints = new OAuth2Endpoints(new OAuth2TokenEndpoint(config, https, grants, logger), new OAuth2Authorize(config, https, issuer, pluginId));
        return new OAuth2Plugin(config, store, endpoints, new OAuth2Authentication(config, services.TimeProvider, logger));
    }
}

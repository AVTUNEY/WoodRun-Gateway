namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapInvalidationFixture : IAsyncLifetime
{
    public const int CacheTtl = 1;

    internal LdapStrategyGateways Gateways { get; } = new();

    public async ValueTask InitializeAsync() => await Gateways.StartAsync(static (ldapPort, startTls, upstream) => $$"""
        {"_format_version":"3.0",
         "services":[{"name":"echo","url":"http://127.0.0.1:{{upstream.HttpPort}}","routes":[
          {{LdapAccessConfig.Route("ldapauth.test", LdapAccessConfig.Plugin(ldapPort, startTls, ""","cache_ttl":1"""))}}]}]}
        """);

    public ValueTask DisposeAsync() => Gateways.DisposeAsync();
}

namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapMultipleAuthFixture : IAsyncLifetime
{
    internal LdapStrategyGateways Gateways { get; } = new();

    public async ValueTask InitializeAsync() => await Gateways.StartAsync(LdapMultipleAuthConfig.Create);

    public ValueTask DisposeAsync() => Gateways.DisposeAsync();
}

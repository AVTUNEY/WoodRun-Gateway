namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

public sealed class LdapAccessFixture : IAsyncLifetime
{
    internal LdapStrategyGateways Gateways { get; } = new();

    public async ValueTask InitializeAsync() => await Gateways.StartAsync(LdapAccessConfig.Access);

    public ValueTask DisposeAsync() => Gateways.DisposeAsync();
}

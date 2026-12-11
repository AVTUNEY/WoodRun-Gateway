namespace WoodRun.Plugins.Auth.Tests.LdapAuth;

internal sealed class LdapStrategyGateways : IAsyncDisposable
{
    public const string NonSecure = "non-secure";
    public const string StartTls = "starttls";

    private readonly Dictionary<string, LdapGateway> _gateways = new(StringComparer.Ordinal);
    private LdapEchoUpstream? _upstream;

    public LdapTestServer Server { get; } = new();

    public LdapManualTime Time { get; } = new();

    public static TheoryData<string> Strategies => [NonSecure, StartTls];

    public LdapGateway Gateway(string strategy) => _gateways[strategy];

    public async Task StartAsync(Func<int, bool, LdapEchoUpstream, string> config)
    {
        _upstream = await LdapEchoUpstream.StartAsync();
        foreach (var strategy in (string[])[NonSecure, StartTls])
        {
            _gateways[strategy] = await LdapGateway.StartAsync(config(Server.Port, strategy == StartTls, _upstream), Time);
        }
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var gateway in _gateways.Values)
        {
            await gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }

        await Server.DisposeAsync();
    }
}

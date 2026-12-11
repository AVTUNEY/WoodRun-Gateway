using System.Net;
using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

internal sealed record StatsdScenario(string Config, int Index = 1, string? ServiceName = "", bool KeyAuth = true, bool Exact = false)
{
    public const string Username = "bob";
    public const string CustomId = "robert";

    public string Host => $"logging{Index}.test";

    public async Task<StatsdRun> RunAsync(int count)
    {
        await using var server = new StatsdMetricServer();
        await using var upstream = await StatsdUpstream.StartHttpAsync();
        await using var gateway = await StatsdGateway.StartAsync(Declarative(upstream.Port, StatsdDeclarative.Plugin("statsd", Config, server.Port)));

        var (status, _) = await StatsdRequests.GetAsync(gateway.Proxy, Host, "/request?apikey=" + StatsdDeclarative.ApiKey);

        Assert.Equal(HttpStatusCode.OK, status);
        var metrics = Exact ? await server.CollectExactlyAsync(count) : await server.CollectAsync(count);
        return new StatsdRun(metrics, gateway.Hostname.Replace('.', '_'));
    }

    private string Declarative(int upstreamPort, string plugin)
    {
        var name = ServiceName == "" ? $"statsd{Index}" : ServiceName;
        string[] plugins = KeyAuth ? [StatsdDeclarative.KeyAuth, plugin] : [plugin];
        var route = StatsdDeclarative.Route(StatsdDeclarative.RouteId(Index), Host, plugins);
        var service = StatsdDeclarative.Service(StatsdDeclarative.ServiceId(Index), name, $"http://127.0.0.1:{upstreamPort}", route);
        return StatsdDeclarative.Config(Username, CustomId, [service]);
    }
}

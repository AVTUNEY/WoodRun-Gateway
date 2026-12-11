using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdServiceIdentifierTests
{
    [Fact(DisplayName = "Plugin: statsd (log) metrics logs service by service_id")]
    public async Task Logs_service_by_id()
    {
        var metrics = await RunAsync(22, "statsd22", "service_id");

        StatsdLines.Contains(metrics, $"woodrun.service.{StatsdDeclarative.ServiceId(22)}.request.count:1|c");
        StatsdLines.Contains(metrics, $"woodrun.service.{StatsdDeclarative.ServiceId(22)}.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs service by service_host")]
    public async Task Logs_service_by_name_for_route_23()
    {
        var metrics = await RunAsync(23, "statsd23", "service_name");

        StatsdLines.Contains(metrics, "woodrun.service.statsd23.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.statsd23.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs service by service_name")]
    public async Task Logs_service_by_host_for_route_24()
    {
        var metrics = await RunAsync(24, "statsd24", "service_host");

        StatsdLines.Contains(metrics, "woodrun.service.127_0_0_1.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.127_0_0_1.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs service by service_name_or_host falls back to service host when service name is not set")]
    public async Task Falls_back_to_service_host()
    {
        var metrics = await RunAsync(100, null, "service_name_or_host");

        StatsdLines.Contains(metrics, "woodrun.service.127_0_0_1.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.127_0_0_1.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics logs service by service_name emits unnamed if service name is not set")]
    public async Task Emits_unnamed_service()
    {
        var metrics = await RunAsync(101, null, "service_name");

        StatsdLines.Contains(metrics, "woodrun.service.unnamed.request.count:1|c");
        StatsdLines.Contains(metrics, "woodrun.service.unnamed.status.200:1|c");
    }

    [Fact(DisplayName = "Plugin: statsd (log) hostname_in_prefix prefixes metric names with the hostname")]
    public async Task Prefixes_metric_names_with_the_hostname()
    {
        var metrics = Metrics("service_name");
        var run = await new StatsdScenario($$"""{"metrics":{{metrics}},"hostname_in_prefix":true}""", 102, ServiceName: null, Exact: true).RunAsync(2);

        StatsdLines.Contains(run.Metrics, $"woodrun.node.{run.Hostname}.service.unnamed.request.count:1|c");
        StatsdLines.Contains(run.Metrics, $"woodrun.node.{run.Hostname}.service.unnamed.status.200:1|c");
    }

    private static async Task<IReadOnlyList<string>> RunAsync(int index, string? serviceName, string identifier)
    {
        var run = await new StatsdScenario($$"""{"metrics":{{Metrics(identifier)}}}""", index, serviceName, Exact: true).RunAsync(2);
        Assert.Equal(2, run.Metrics.Count);
        return run.Metrics;
    }

    private static string Metrics(string identifier) =>
        $$"""[{"name":"request_count","stat_type":"counter","sample_rate":1,"service_identifier":"{{identifier}}"},{"name":"status_count","stat_type":"counter","sample_rate":1,"service_identifier":"{{identifier}}"}]""";
}

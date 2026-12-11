using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdSingleMetricTests
{
    [Theory(DisplayName = "Plugin: statsd (log) metrics logs a single configured metric")]
    [InlineData(5, """{"name":"request_count","stat_type":"counter","sample_rate":1}""", false, "woodrun.service.statsd5.request.count:1|c")]
    [InlineData(3, """{"name":"status_count","stat_type":"counter","sample_rate":1}""", false, "woodrun.service.statsd3.status.200:1|c")]
    [InlineData(4, """{"name":"request_size","stat_type":"counter","sample_rate":1}""", false, "woodrun.service.statsd4.request.size:{d+}|c")]
    [InlineData(2, """{"name":"latency","stat_type":"timer"}""", false, "woodrun.service.statsd2.latency:{d+}|ms")]
    [InlineData(6, """{"name":"response_size","stat_type":"counter","sample_rate":1}""", false, "woodrun.service.statsd6.response.size:{d+}|c")]
    [InlineData(7, """{"name":"upstream_latency","stat_type":"timer"}""", false, "woodrun.service.statsd7.upstream_latency:{d+}|ms")]
    [InlineData(8, """{"name":"gateway_latency","stat_type":"timer"}""", false, "woodrun.service.statsd8.gateway_latency:{d+}|ms")]
    [InlineData(9, """{"name":"unique_users","stat_type":"set","consumer_identifier":"custom_id"}""", true, "woodrun.service.statsd9.user.uniques:robert|s")]
    [InlineData(10, """{"name":"status_count_per_user","stat_type":"counter","consumer_identifier":"custom_id","sample_rate":1}""", true, "woodrun.service.statsd10.user.robert.status.200:1|c")]
    [InlineData(11, """{"name":"request_per_user","stat_type":"counter","consumer_identifier":"username","sample_rate":1}""", true, "woodrun.service.statsd11.user.bob.request.count:1|c")]
    [InlineData(12, """{"name":"latency","stat_type":"gauge","sample_rate":1}""", true, "woodrun.service.statsd12.latency:{d+}|g")]
    [InlineData(14, """{"name":"unique_users","stat_type":"set","consumer_identifier":"consumer_id"}""", true, "woodrun.service.statsd14.user.uniques:" + StatsdDeclarative.ConsumerId + "|s")]
    [InlineData(17, """{"name":"status_count_per_workspace","stat_type":"counter","sample_rate":1,"workspace_identifier":"workspace_name"}""", false, "woodrun.service.statsd17.workspace.default.status.200:1|c")]
    public async Task Logs_one_metric(int index, string metric, bool keyAuth, string expected)
    {
        var run = await new StatsdScenario($$"""{"metrics":[{{metric}}]}""", index, KeyAuth: keyAuth, Exact: true).RunAsync(1);

        StatsdLines.Matches(expected, Assert.Single(run.Metrics));
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics status_count_per_user_per_route")]
    public async Task Logs_status_count_per_user_per_route()
    {
        var run = await new StatsdScenario("""{"metrics":[{"name":"status_count_per_user_per_route","stat_type":"counter","consumer_identifier":"username","sample_rate":1}]}""", 15, Exact: true).RunAsync(1);

        StatsdLines.Matches($"woodrun.route.{StatsdDeclarative.RouteId(15)}.user.bob.status.200:1|c", Assert.Single(run.Metrics));
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics status_count_per_workspace (workspace_id)")]
    public async Task Logs_status_count_per_workspace_id()
    {
        var run = await new StatsdScenario("""{"metrics":[{"name":"status_count_per_workspace","stat_type":"counter","sample_rate":1,"workspace_identifier":"workspace_id"}]}""", 16, KeyAuth: false, Exact: true).RunAsync(1);

        StatsdLines.Matches($"woodrun.service.statsd16.workspace.{StatsdDeclarative.WorkspaceId}.status.200:1|c", Assert.Single(run.Metrics));
    }

    [Fact(DisplayName = "Plugin: statsd (log) metrics sends the sample rate when it is not 1")]
    public async Task Logs_sample_rate()
    {
        var run = await new StatsdScenario("""{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":0.5}]}""", 5, KeyAuth: false, Exact: true).RunAsync(1);

        StatsdLines.Matches("woodrun.service.statsd5.request.count:1|c|@0.5", Assert.Single(run.Metrics));
    }
}

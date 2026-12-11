using WoodRun.Plugins.Observability.Tests.Support;

namespace WoodRun.Plugins.Observability.Tests.Datadog;

public sealed class DatadogLogTests
{
    [Fact(DisplayName = "Plugin: datadog (log) logs metrics over UDP")]
    public async Task Logs_metrics_over_udp()
    {
        var metrics = await new DatadogScenario("{}", "dd1").RunAsync(DatadogScenario.DefaultMetricsCount);

        DatadogScenario.AssertDefaultMetrics(metrics, "woodrun", "name:dd1,status:200,consumer:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics over UDP with custom prefix")]
    public async Task Logs_metrics_with_custom_prefix()
    {
        var metrics = await new DatadogScenario("""{"prefix":"prefix"}""", "dd4").RunAsync(DatadogScenario.DefaultMetricsCount);

        DatadogScenario.AssertDefaultMetrics(metrics, "prefix", "name:dd4,status:200,consumer:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics over UDP with custom tag names")]
    public async Task Logs_metrics_with_custom_tag_names()
    {
        var metrics = await new DatadogScenario("""{"service_name_tag":"upstream","status_tag":"http_status","consumer_tag":"user"}""", "dd6").RunAsync(DatadogScenario.DefaultMetricsCount);

        DatadogScenario.AssertDefaultMetrics(metrics, "woodrun", "upstream:dd6,http_status:200,user:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs only given metrics")]
    public async Task Logs_only_given_metrics()
    {
        var metrics = await new DatadogScenario("""{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1}]}""", "dd2", KeyAuth: false).RunAsync(1);

        Assert.Equal("woodrun.request.count:1|c|#name:dd2,status:200", Assert.Single(metrics));
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics with tags")]
    public async Task Logs_metrics_with_tags()
    {
        const string Metrics = """
            [{"name":"request_count","stat_type":"counter","sample_rate":1,"tags":["T2:V2","T3:V3","T4"]},
             {"name":"latency","stat_type":"gauge","sample_rate":1,"tags":["T2:V2:V3","T4"]},
             {"name":"request_size","stat_type":"distribution","sample_rate":1,"tags":[]}]
            """;
        var metrics = await new DatadogScenario($$"""{"metrics":{{Metrics}}}""", "dd3", KeyAuth: false).RunAsync(3);

        StatsdLines.Contains(metrics, "woodrun.request.count:1|c|#name:dd3,status:200,T2:V2,T3:V3,T4");
        StatsdLines.Contains(metrics, "woodrun.latency:{d+}|g|#name:dd3,status:200,T2:V2:V3,T4");
        StatsdLines.Contains(metrics, "woodrun.request.size:{d+}|d|#name:dd3,status:200");
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics to host/port defined via environment variables")]
    public async Task Logs_metrics_to_the_agent_from_the_environment()
    {
        var metrics = await new DatadogScenario("""{"host":null,"port":null}""", "dd5", UseAgent: true).RunAsync(DatadogScenario.DefaultMetricsCount);

        DatadogScenario.AssertDefaultMetrics(metrics, "woodrun", "name:dd5,status:200,consumer:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) logs metrics in several batches")]
    public async Task Logs_metrics_in_several_batches()
    {
        var metrics = await new DatadogScenario("""{"queue_size":2}""", "dd7").RunAsync(DatadogScenario.DefaultMetricsCount);

        DatadogScenario.AssertDefaultMetrics(metrics, "woodrun", "name:dd7,status:200,consumer:bar,app:woodrun");
    }

    [Fact(DisplayName = "Plugin: datadog (log) no more messages than expected")]
    public async Task Sends_no_more_messages_than_expected()
    {
        var metrics = await new DatadogScenario("""{"queue_size":2}""", "dd7").RunAsync(DatadogScenario.DefaultMetricsCount);

        Assert.Equal(DatadogScenario.DefaultMetricsCount, metrics.Count);
    }
}

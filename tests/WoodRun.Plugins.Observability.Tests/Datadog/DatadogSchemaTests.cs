using System.Text.Json.Nodes;
using WoodRun.Plugins.Observability.Datadog;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Observability.Tests.Datadog;

public sealed class DatadogSchemaTests
{
    private static readonly DatadogDefinition _definition = new();

    [Theory(DisplayName = "Plugin: datadog (schema) accepts")]
    [InlineData("{}")]
    [InlineData("""{"host":null,"port":null}""")]
    [InlineData("""{"metrics":[]}""")]
    [InlineData("""{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1,"tags":["K1:V1"]}]}""")]
    [InlineData("""{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1,"tags":[]}]}""")]
    public void Accepts(string config) => Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Fact(DisplayName = "Plugin: datadog (schema) rejects if name or stat not defined")]
    public void Rejects_missing_name_or_stat_type()
    {
        AssertMetricErrors("""{"name":"request_count","sample_rate":1}""", """[{"stat_type":"field required for entity check"}]""");
        AssertMetricErrors("""{"stat_type":"counter","sample_rate":1}""", """[{"name":"required field missing"}]""");
    }

    [Fact(DisplayName = "Plugin: datadog (schema) rejects counters without sample rate")]
    public void Rejects_counters_without_sample_rate() =>
        Assert.False(PluginConfigValidator.Validate(_definition, """{"metrics":[{"name":"request_count","stat_type":"counter"}]}""").IsValid);

    [Fact(DisplayName = "Plugin: datadog (schema) rejects invalid metrics name")]
    public void Rejects_invalid_metric_name()
    {
        var errors = Errors("""{"name":"invalid_name","stat_type":"counter"}""")![0]!;

        Assert.Equal("expected one of: gateway_latency, latency, request_count, request_size, response_size, upstream_latency", errors["name"]!.GetValue<string>());
        Assert.Equal("required field missing", errors["sample_rate"]!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: datadog (schema) rejects invalid stat type")]
    public void Rejects_invalid_stat_type() =>
        Assert.StartsWith("expected one of: counter", Errors("""{"name":"request_count","stat_type":"invalid_stat"}""")![0]!["stat_type"]!.GetValue<string>(), StringComparison.Ordinal);

    [Fact(DisplayName = "Plugin: datadog (schema) rejects if tags malformed")]
    public void Rejects_malformed_tags() =>
        AssertMetricErrors("""{"name":"request_count","stat_type":"counter","sample_rate":1,"tags":["T1:"]}""", """[{"tags":["invalid value: T1:"]}]""");

    [Fact]
    public void Fills_branded_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("woodrun", config["prefix"]!.GetValue<string>());
        var metrics = config["metrics"]!.AsArray();
        Assert.Equal(6, metrics.Count);
        Assert.All(metrics, static metric => Assert.Equal("app:woodrun", metric!["tags"]![0]!.GetValue<string>()));
        Assert.Equal("gateway_latency", metrics[5]!["name"]!.GetValue<string>());
    }

    private static JsonNode? Errors(string metric) =>
        PluginConfigValidator.Validate(_definition, $$"""{"metrics":[{{metric}}]}""").ConfigError("metrics");

    private static void AssertMetricErrors(string metric, string expected) =>
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), Errors(metric)), Errors(metric)?.ToJsonString());
}

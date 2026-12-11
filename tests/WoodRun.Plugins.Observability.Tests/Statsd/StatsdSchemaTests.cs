using System.Text.Json.Nodes;
using WoodRun.Plugins.Observability.Statsd;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Observability.Tests.Statsd;

public sealed class StatsdSchemaTests
{
    private static readonly StatsdDefinition _definition = new();

    [Theory(DisplayName = "Plugin: statsd (schema) accepts")]
    [InlineData("{}")]
    [InlineData("""{"metrics":[]}""")]
    [InlineData("""{"metrics":[{"name":"request_count","stat_type":"counter","sample_rate":1}]}""")]
    [InlineData("""{"metrics":[{"name":"status_count","stat_type":"counter","sample_rate":1}]}""")]
    [InlineData("""{"metrics":[{"name":"status_count","stat_type":"counter","sample_rate":1,"service_identifier":"service_id"}]}""")]
    [InlineData("""{"metrics":[{"name":"status_count_per_workspace","stat_type":"counter","sample_rate":1,"workspace_identifier":"workspace_id"}]}""")]
    [InlineData("""{"allow_status_codes":[]}""")]
    [InlineData("""{"allow_status_codes":["200-299","300-399"]}""")]
    [InlineData("""{"udp_packet_size":0}""")]
    [InlineData("""{"udp_packet_size":1}""")]
    [InlineData("""{"udp_packet_size":10000}""")]
    [InlineData("""{"consumer_identifier_default":"consumer_id"}""")]
    [InlineData("""{"service_identifier_default":"service_id"}""")]
    [InlineData("""{"workspace_identifier_default":"workspace_id"}""")]
    [InlineData("""{"tag_style":"dogstatsd"}""")]
    [InlineData("""{"tag_style":"influxdb"}""")]
    [InlineData("""{"tag_style":"librato"}""")]
    [InlineData("""{"tag_style":"signalfx"}""")]
    public void Accepts(string config) => Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Fact(DisplayName = "Plugin: statsd (schema) rejects if name or stat not defined")]
    public void Rejects_missing_name_or_stat_type()
    {
        Assert.Equal("field required for entity check", MetricError("""{"name":"request_count","sample_rate":1}""", "stat_type"));
        Assert.Equal("required field missing", MetricError("""{"stat_type":"counter","sample_rate":1}""", "name"));
    }

    [Fact(DisplayName = "Plugin: statsd (schema) rejects counters without sample rate")]
    public void Rejects_counters_without_sample_rate() =>
        Assert.Equal("required field missing", MetricError("""{"name":"request_count","stat_type":"counter"}""", "sample_rate"));

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid metrics name")]
    public void Rejects_invalid_metric_name() =>
        Assert.Equal(
            "expected one of: gateway_latency, latency, request_count, request_per_user, request_size, response_size, status_count, status_count_per_user, unique_users, upstream_latency, status_count_per_workspace, status_count_per_user_per_route, shdict_usage",
            MetricError("""{"name":"invalid_name","stat_type":"counter"}""", "name"));

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid stat type")]
    public void Rejects_invalid_stat_type() =>
        Assert.Equal("expected one of: counter, gauge, histogram, meter, set, timer", MetricError("""{"name":"request_count","stat_type":"invalid_stat"}""", "stat_type"));

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid service identifier")]
    public void Rejects_invalid_service_identifier() =>
        Assert.StartsWith("expected one of: ", MetricError("""{"name":"status_count","stat_type":"counter","sample_rate":1,"service_identifier":"fooo"}""", "service_identifier"), StringComparison.Ordinal);

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid workspace identifier")]
    public void Rejects_invalid_workspace_identifier() =>
        Assert.StartsWith("expected one of: ", MetricError("""{"name":"status_count_per_workspace","stat_type":"counter","sample_rate":1,"workspace_identifier":"fooo"}""", "workspace_identifier"), StringComparison.Ordinal);

    [Theory(DisplayName = "Plugin: statsd (schema) rejects invalid allow status codes")]
    [InlineData("""["test"]""", "invalid value: test")]
    [InlineData("""["$%%"]""", "invalid value: $%%")]
    [InlineData("""["test-test"]""", "invalid value: test-test")]
    [InlineData("""["test-299","300-test"]""", "invalid value: test-299")]
    [InlineData("""["test-299","300-test"]""", "invalid value: 300-test")]
    [InlineData("""["200-300","test-test"]""", "invalid value: test-test")]
    [InlineData("""["200","299"]""", "invalid value: 200")]
    public void Rejects_invalid_allow_status_codes(string codes, string expected)
    {
        var errors = PluginConfigValidator.Validate(_definition, $$"""{"allow_status_codes":{{codes}}}""").ConfigError("allow_status_codes");

        Assert.Contains(expected, Texts(errors));
    }

    [Theory(DisplayName = "Plugin: statsd (schema) rejects invalid udp_packet_size")]
    [InlineData("-1", "value should be between 0 and 65507")]
    [InlineData("\"a\"", "expected a number")]
    [InlineData("65508", "value should be between 0 and 65507")]
    public void Rejects_invalid_udp_packet_size(string size, string expected) =>
        Assert.Equal(expected, PluginConfigValidator.Validate(_definition, $$"""{"udp_packet_size":{{size}}}""").ConfigError("udp_packet_size")!.GetValue<string>());

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid identifier_default")]
    public void Rejects_invalid_identifier_defaults()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"consumer_identifier_default":"invalid type","service_identifier_default":"invalid type","workspace_identifier_default":"invalid type"}""");

        Assert.Equal("expected one of: consumer_id, custom_id, username", validation.ConfigError("consumer_identifier_default")!.GetValue<string>());
        Assert.Equal("expected one of: service_id, service_name, service_host, service_name_or_host", validation.ConfigError("service_identifier_default")!.GetValue<string>());
        Assert.Equal("expected one of: workspace_id, workspace_name", validation.ConfigError("workspace_identifier_default")!.GetValue<string>());
    }

    [Fact(DisplayName = "Plugin: statsd (schema) rejects invalid tag_style")]
    public void Rejects_invalid_tag_style() =>
        Assert.Equal("expected one of: dogstatsd, influxdb, librato, signalfx", PluginConfigValidator.Validate(_definition, """{"tag_style":"invalid type"}""").ConfigError("tag_style")!.GetValue<string>());

    [Fact]
    public void Fills_branded_defaults()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("woodrun", config["prefix"]!.GetValue<string>());
        Assert.Equal("localhost", config["host"]!.GetValue<string>());
        Assert.Equal(8125, config["port"]!.GetValue<double>());
        Assert.Equal(13, config["metrics"]!.AsArray().Count);
        Assert.Contains(config["metrics"]!.AsArray(), static metric => metric!["name"]!.GetValue<string>() == "gateway_latency");
    }

    private static string? MetricError(string metric, string field) =>
        PluginConfigValidator.Validate(_definition, $$"""{"metrics":[{{metric}}]}""").ConfigError("metrics")?[0]?[field]?.GetValue<string>();

    private static List<string> Texts(JsonNode? errors) => errors switch
    {
        JsonArray array => [.. array.Where(static item => item is not null).Select(static item => item!.GetValue<string>())],
        JsonObject table => [.. table.Select(static pair => pair.Value!.GetValue<string>())],
        _ => [],
    };
}

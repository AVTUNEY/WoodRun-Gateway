using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Observability.Prometheus;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Observability.Tests.Prometheus;

public sealed class MetricsRegistryTests
{
    [Fact]
    public void Renders_histograms_with_sorted_unpadded_buckets()
    {
        var registry = new MetricsRegistry("woodrun_");
        var family = registry.Register(new MetricFamily("latency_ms", "Latency", MetricKind.Histogram, ["route"], [1, 10, 100]));

        registry.Observe(family, ["r"], 5);
        registry.Observe(family, ["r"], 50);
        var lines = registry.Render(localOnly: false).Split('\n');

        Assert.Equal(
            [
                "# HELP woodrun_latency_ms Latency",
                "# TYPE woodrun_latency_ms histogram",
                "woodrun_latency_ms_bucket{route=\"r\",le=\"10\"} 1",
                "woodrun_latency_ms_bucket{route=\"r\",le=\"100\"} 2",
                "woodrun_latency_ms_bucket{route=\"r\",le=\"+Inf\"} 2",
                "woodrun_latency_ms_count{route=\"r\"} 2",
                "woodrun_latency_ms_sum{route=\"r\"} 55",
                "",
            ],
            lines);
    }

    [Fact]
    public void Escapes_label_values() =>
        Assert.Equal("m{a=\"x\\\"y\\\\z\"}", MetricText.Name("m", ["a"], ["x\"y\\z"]));

    [Theory]
    [InlineData(new[] { 1.0, 2, 5, 6000 }, "6.1")]
    [InlineData(new[] { 0.00005, 10, 1000 }, "10.5")]
    public void Pads_bucket_labels_for_sorting(double[] buckets, string format) =>
        Assert.Equal(format, MetricText.BucketFormat(buckets));

    [Fact]
    public void Shows_only_local_metrics_when_no_instance_is_configured()
    {
        var definition = new PrometheusDefinition(PluginServices.Default);
        definition.Configure([]);

        var output = definition.Exporter.Collect();

        Assert.Contains("woodrun_node_info{", output, StringComparison.Ordinal);
        Assert.DoesNotContain("nginx_metric_errors_total", output, StringComparison.Ordinal);
    }

    [Fact]
    public void Schema_defaults_every_flag_to_false()
    {
        var config = PluginConfigValidator.Validate(new PrometheusDefinition(PluginServices.Default), "{}").Entity!["config"]!;

        Assert.False(config["status_code_metrics"]!.GetValue<bool>());
        Assert.False(config["per_consumer"]!.GetValue<bool>());
    }
}

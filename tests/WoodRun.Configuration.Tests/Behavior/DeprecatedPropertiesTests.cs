using WoodRun.Configuration.Tests.Support;

namespace WoodRun.Configuration.Tests.Behavior;

public sealed class DeprecatedPropertiesTests
{
    [Fact]
    public void Load_AcceptsTheDeprecatedStrictWorkerConsistency()
    {
        var result = TestConfiguration.Load(overrides: new() { ["worker_consistency"] = "strict" });

        Assert.Null(result.Error);
        Assert.Equal("strict", result.Configuration!.Runtime.WorkerConsistency);
        Assert.Contains("the configuration value 'strict' for configuration property 'worker_consistency' is deprecated", result.Configuration.Warnings);
    }

    [Theory]
    [InlineData("on", null, true)]
    [InlineData("on", "on", true)]
    [InlineData("off", "on", true)]
    [InlineData("on", "off", false)]
    [InlineData("off", "off", false)]
    public void Load_IgnoresTheUnknownPrivilegedAgentProperty(string privilegedAgent, string? dedicatedProcessing, bool expected)
    {
        var overrides = new Dictionary<string, ConfigurationValue> { ["privileged_agent"] = privilegedAgent };
        if (dedicatedProcessing is not null)
        {
            overrides["dedicated_config_processing"] = dedicatedProcessing;
        }

        var configuration = TestConfiguration.LoadValid(overrides: overrides);

        Assert.Equal(expected, configuration.Flag("dedicated_config_processing"));
        Assert.False(configuration.Values.ContainsKey("privileged_agent"));
    }

    [Fact]
    public void Load_AliasesOpentelemetryTracing()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["opentelemetry_tracing"] = "request,router" });
        Assert.Equal(["request", "router"], configuration.Runtime.TracingInstrumentations);
        Assert.Contains("the 'opentelemetry_tracing' configuration property is deprecated, use 'tracing_instrumentations' instead", configuration.Warnings);

        configuration = TestConfiguration.LoadValid(overrides: new() { ["opentelemetry_tracing"] = "request,router", ["tracing_instrumentations"] = "balancer" });
        Assert.Equal(["balancer"], configuration.Runtime.TracingInstrumentations);
    }

    [Fact]
    public void Load_AliasesOpentelemetryTracingSamplingRate()
    {
        var configuration = TestConfiguration.LoadValid(overrides: new() { ["opentelemetry_tracing_sampling_rate"] = 0.5 });
        Assert.Equal(0.5, configuration.Runtime.TracingSamplingRate);

        configuration = TestConfiguration.LoadValid(overrides: new() { ["opentelemetry_tracing_sampling_rate"] = 0.5, ["tracing_sampling_rate"] = 0.75 });
        Assert.Equal(0.75, configuration.Runtime.TracingSamplingRate);
    }
}

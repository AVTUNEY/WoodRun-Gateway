using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.ResponseRatelimiting;

namespace WoodRun.Plugins.Traffic.Tests.ResponseRatelimiting;

public sealed class ResponseRatelimitingApiTests
{
    private static readonly ResponseRatelimitingDefinition _definition = new();

    [Fact(DisplayName = "Plugin: response-rate-limiting (API) POST errors on empty config")]
    public void Errors_on_empty_config()
    {
        var validation = PluginConfigValidator.Validate(_definition, "{}");

        Assert.False(validation.IsValid);
        Assert.Equal("""{"config":{"limits":"required field missing"}}""", RawJson.Of(validation.Errors!.ToJson()));
    }

    [Fact(DisplayName = "Plugin: response-rate-limiting (API) POST accepts proper config and sets local policy by default")]
    public void Accepts_proper_config_and_defaults_to_the_local_policy()
    {
        var config = PluginConfigValidator.Validate(_definition, """{"limits":{"video":{"second":10}}}""").Entity!["config"]!;

        Assert.Equal(10, config["limits"]!["video"]!["second"]!.GetValue<double>());
        Assert.Equal("local", config["policy"]!.GetValue<string>());
    }
}

using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.BotDetection;

namespace WoodRun.Plugins.Traffic.Tests.BotDetection;

public sealed class BotDetectionSchemaTests
{
    private const string BadRegex = """(https?:\/\/.*""";

    private static readonly BotDetectionDefinition _definition = new();

    [Fact(DisplayName = "Plugin: bot-detection (API) fails when using a bad regex in allow")]
    public void Rejects_a_bad_regex_in_allow()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"allow":["(https?:\\/\\/.*"]}""");

        Assert.False(validation.IsValid);
        Assert.Equal(RawJson.Of(new System.Text.Json.Nodes.JsonArray("not a valid regex: " + BadRegex)), RawJson.Of(validation.ConfigError("allow")));
    }

    [Fact(DisplayName = "Plugin: bot-detection (API) fails when using a bad regex in deny")]
    public void Rejects_a_bad_regex_in_deny()
    {
        var validation = PluginConfigValidator.Validate(_definition, """{"deny":["(https?:\\/\\/.*"]}""");

        Assert.False(validation.IsValid);
        Assert.Equal(RawJson.Of(new System.Text.Json.Nodes.JsonArray("not a valid regex: " + BadRegex)), RawJson.Of(validation.ConfigError("deny")));
    }

    [Fact]
    public void Defaults_both_lists_to_empty_arrays()
    {
        var config = PluginConfigValidator.Validate(_definition, "{}").Entity!["config"]!;

        Assert.Equal("[]", RawJson.Of(config["allow"]));
        Assert.Equal("[]", RawJson.Of(config["deny"]));
    }

    [Fact]
    public void Refuses_consumer_scoping() =>
        Assert.False(PluginConfigValidator.Validate(_definition, "{}", """{"consumer":{"id":"6c4bd7c1-4a3b-4b2b-9a0e-1c2d3e4f5a6b"}}""").IsValid);
}

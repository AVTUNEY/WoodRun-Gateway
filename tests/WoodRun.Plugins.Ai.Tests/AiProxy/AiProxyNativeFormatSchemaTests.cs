using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.AiProxy;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AiProxyNativeFormatSchemaTests
{
    private const string Auth = "\"auth\":{\"param_name\":\"apikey\",\"param_value\":\"key\",\"param_location\":\"query\",\"header_name\":\"Authorization\",\"header_value\":\"Bearer token\",\"allow_override\":false}";

    private static readonly AiProxyDefinition _definition = new(PluginServices.Default);

    [Fact(DisplayName = "ai-proxy: (schema) native llm_format can only use llm/v1/chat route_type")]
    public void Native_format_requires_chat()
    {
        var rejected = Validate("llm/v1/completions", Auth, "gemini", "gemini");
        var accepted = Validate("llm/v1/chat", Auth, "gemini", "gemini");

        Assert.False(rejected.IsValid);
        Assert.Equal("native provider options in llm_format can only be used with the 'llm/v1/chat' route_type", rejected.Errors!.ToJson()["@entity"]![0]!.GetValue<string>());
        Assert.Equal("value must be llm/v1/chat", rejected.ConfigError("route_type")!.GetValue<string>());
        Assert.True(accepted.IsValid);
        Assert.Null(accepted.Errors);
    }

    [Theory(DisplayName = "ai-proxy: (schema) native llm_format can only use its own provider")]
    [InlineData("bedrock")]
    [InlineData("gemini")]
    public void Native_format_requires_its_provider(string format)
    {
        var rejected = Validate("llm/v1/chat", Auth, "openai", format);
        var accepted = Validate("llm/v1/chat", "\"auth\":{\"allow_override\":false}", format, format);

        Assert.False(rejected.IsValid);
        Assert.Equal($"native llm_format '{format}' can only be used with the '{format}' model.provider", rejected.Errors!.ToJson()["@entity"]![0]!.GetValue<string>());
        Assert.Equal($"value must be {format}", rejected.ConfigError("model")!["provider"]!.GetValue<string>());
        Assert.True(accepted.IsValid);
        Assert.Null(accepted.Errors);
    }

    private static PluginValidation Validate(string routeType, string auth, string provider, string format) =>
        PluginConfigValidator.Validate(_definition, $$$$"""
            {"route_type":"{{{{routeType}}}}",{{{{auth}}}},
             "model":{"name":"{{{{provider}}}}","provider":"{{{{provider}}}}","options":{"max_tokens":256,"temperature":1.0,"upstream_url":"http://nowhere"}},
             "llm_format":"{{{{format}}}}"}
            """);
}

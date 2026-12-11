using WoodRun.Plugins.Testing;
using WoodRun.Plugins.Traffic.ProxyCache;

namespace WoodRun.Plugins.Traffic.Tests.ProxyCache;

public sealed class ProxyCacheSchemaTests
{
    private static readonly ProxyCacheDefinition _definition = new();

    [Theory(DisplayName = "proxy-cache schema accepts")]
    [InlineData("""{"strategy":"memory"}""")]
    [InlineData("""{"strategy":"memory","response_code":[200,301],"request_method":["GET"],"content_type":["text/plain","application/json"]}""")]
    [InlineData("""{"strategy":"memory","response_code":[123,200]}""")]
    [InlineData("""{"strategy":"memory","vary_query_params":["foo"]}""")]
    [InlineData("""{"strategy":"memory","vary_headers":["foo"]}""")]
    [InlineData("""{"strategy":"memory","content_type":["application/*","*/text"]}""")]
    [InlineData("""{"strategy":"memory","content_type":["application/json; charset=UTF-8"]}""")]
    public void Accepts_valid_configs(string config) =>
        Assert.True(PluginConfigValidator.Validate(_definition, config).IsValid);

    [Fact(DisplayName = "proxy-cache schema defines default content-type values")]
    public void Defaults_content_types() =>
        Assert.Equal("""["text/plain","application/json"]""", PluginConfigValidator.Validate(_definition, """{"strategy":"memory"}""").Entity!["config"]!["content_type"]!.ToJsonString());

    [Theory(DisplayName = "proxy-cache schema errors")]
    [InlineData("""{"strategy":"memory","response_code":[99]}""", "response_code", """["value should be between 100 and 900"]""")]
    [InlineData("""{"strategy":"memory","response_code":[]}""", "response_code", "\"length must be at least 1\"")]
    [InlineData("""{"strategy":"memory","response_code":"200"}""", "response_code", "\"expected an array\"")]
    [InlineData("""{"strategy":"memory","response_code":[true,"alo",123]}""", "response_code", """["expected an integer","expected an integer"]""")]
    [InlineData("""{"strategy":"memory","response_code":[200.5]}""", "response_code", """["expected an integer"]""")]
    [InlineData("""{"strategy":"memory","cache_ttl":-1}""", "cache_ttl", "\"value must be greater than 0\"")]
    public void Rejects_invalid_configs(string config, string field, string expected) =>
        Assert.Equal(expected, RawJson.Of(PluginConfigValidator.Validate(_definition, config).ConfigError(field)));

    [Fact]
    public void Requires_a_known_dictionary() =>
        Assert.Equal(
            """["missing shared dict 'other'"]""",
            RawJson.Of(PluginConfigValidator.Validate(_definition, """{"strategy":"memory","memory":{"dictionary_name":"other"}}""").Errors!.ToJson()["@entity"]));
}

using System.Text.Json.Nodes;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.AiRequestTransformer;
using WoodRun.Plugins.Ai.Tests.Support;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Ai.Tests.AiRequestTransformer;

public sealed class AiRequestTransformerSchemaTests
{
    private static readonly AiRequestTransformerDefinition _definition = new(PluginServices.Default);

    [Fact(DisplayName = "ai-request-transformer: (schema) must be 'llm/v1/chat' route type")]
    public void Requires_chat_route_type()
    {
        var result = Validate(string.Concat("{\"llm\":", AiTransformerConfigs.SchemaLlm("llm/v1/completions"), "}"));

        Assert.False(result.IsValid);
        AiJson.Same(
            JsonNode.Parse("""{"@entity":["'config.llm.route_type' must be 'llm/v1/chat' for AI transformer plugins"],"config":{"llm":{"route_type":"value must be llm/v1/chat"},"prompt":"required field missing"}}"""),
            result.Errors!.ToJson());
    }

    [Fact(DisplayName = "ai-request-transformer: (schema) requires 'https_proxy_host' and 'https_proxy_port' to be set together")]
    public void Requires_https_proxy_pair()
    {
        var result = Validate(string.Concat("{\"prompt\":\"anything\",\"https_proxy_host\":\"proxy.test\",\"llm\":", AiTransformerConfigs.SchemaLlm("llm/v1/chat"), "}"));

        Assert.False(result.IsValid);
        AiJson.Same(
            JsonNode.Parse("""{"@entity":["all or none of these fields must be set: 'config.https_proxy_host', 'config.https_proxy_port'"]}"""),
            result.Errors!.ToJson());
    }

    [Fact(DisplayName = "ai-request-transformer: (schema) requires 'http_proxy_host' and 'http_proxy_port' to be set together")]
    public void Requires_http_proxy_pair()
    {
        var result = Validate(string.Concat("{\"prompt\":\"anything\",\"http_proxy_host\":\"proxy.test\",\"llm\":", AiTransformerConfigs.SchemaLlm("llm/v1/chat"), "}"));

        Assert.False(result.IsValid);
        AiJson.Same(
            JsonNode.Parse("""{"@entity":["all or none of these fields must be set: 'config.http_proxy_host', 'config.http_proxy_port'"]}"""),
            result.Errors!.ToJson());
    }

    private static PluginValidation Validate(string config) => PluginConfigValidator.Validate(_definition, config);
}

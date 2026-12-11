using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.AiProxy;
using WoodRun.Plugins.Testing;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AiProxySchemaTests
{
    private const string OpenAiModel = "\"model\":{\"name\":\"openai\",\"provider\":\"openai\",\"options\":{\"max_tokens\":256,\"temperature\":1.0,\"upstream_url\":\"http://nowhere\"}}";

    private static readonly AiProxyDefinition _definition = new(PluginServices.Default);

    [Fact(DisplayName = "ai-proxy: (schema) requires upstream_url when using self-hosted llama2 model")]
    public void Llama2_requires_upstream_url()
    {
        var result = Validate("""{"route_type":"llm/v1/chat","auth":{"header_name":"Authorization","header_value":"Bearer token"},"model":{"name":"llama-2-7b-chat-hf","provider":"llama2","options":{"max_tokens":256,"temperature":1.0,"llama2_format":"raw"}}}""");

        Assert.Equal("must set 'model.options.upstream_url' for self-hosted providers/models", EntityError(result));
        Assert.False(result.IsValid);
    }

    [Theory(DisplayName = "ai-proxy: (schema) does not require API auth for self-hosted models")]
    [InlineData("llama2", "\"llama2_format\":\"raw\"")]
    [InlineData("mistral", "\"mistral_format\":\"ollama\"")]
    public void Self_hosted_models_need_no_auth(string provider, string format)
    {
        var result = Validate($$$$"""{"route_type":"llm/v1/chat","model":{"name":"llama-2-7b-chat-hf","provider":"{{{{provider}}}}","options":{"max_tokens":256,"temperature":1.0,"upstream_url":"http://nowhere",{{{{format}}}}}}}""");

        Assert.True(result.IsValid);
        Assert.Null(result.Errors);
    }

    [Fact(DisplayName = "ai-proxy: (schema) requires [anthropic_version] field when anthropic provider is used")]
    public void Anthropic_requires_version()
    {
        var result = Validate("""{"route_type":"llm/v1/chat","auth":{"header_name":"x-api-key","header_value":"anthropic_key"},"model":{"name":"anthropic-chat","provider":"anthropic","options":{"max_tokens":256,"temperature":1.0}}}""");

        Assert.Equal("must set 'model.options.anthropic_version' for anthropic provider", EntityError(result));
        Assert.False(result.IsValid);
    }

    [Fact(DisplayName = "ai-proxy: (schema) do not support log statistics when /chat route_type is used for anthropic provider")]
    public void Anthropic_completions_reject_statistics()
    {
        var result = Validate("""{"route_type":"llm/v1/completions","auth":{"header_name":"x-api-key","header_value":"anthropic_key"},"model":{"name":"anthropic-chat","provider":"anthropic","options":{"max_tokens":256,"temperature":1.0,"anthropic_version":"2021-09-01"}},"logging":{"log_statistics":true}}""");

        Assert.False(result.IsValid);
        Assert.Equal("anthropic does not support statistics when route_type is llm/v1/completions", EntityError(result));
    }

    [Fact(DisplayName = "ai-proxy: (schema) requires [azure_instance] field when azure provider is used")]
    public void Azure_requires_instance()
    {
        var result = Validate("""{"route_type":"llm/v1/chat","auth":{"header_name":"Authorization","header_value":"Bearer token"},"model":{"name":"azure-chat","provider":"azure","options":{"max_tokens":256,"temperature":1.0}}}""");

        Assert.Equal("must set 'model.options.azure_instance' for azure provider", EntityError(result));
        Assert.False(result.IsValid);
    }

    [Fact(DisplayName = "ai-proxy: (schema) requires both [config.auth.header_name] and [config.auth.header_value] to be set")]
    public void Header_auth_is_mutually_required()
    {
        var rejected = Validate($$"""{"route_type":"llm/v1/chat","auth":{"header_name":"Authorization"},{{OpenAiModel}}}""");
        var accepted = Validate($$"""{"route_type":"llm/v1/chat","auth":{"header_name":"Authorization","header_value":"Bearer token"},{{OpenAiModel}}}""");

        Assert.Equal("all or none of these fields must be set: 'auth.header_name', 'auth.header_value'", EntityError(rejected));
        Assert.False(rejected.IsValid);
        Assert.Null(accepted.Errors);
        Assert.True(accepted.IsValid);
    }

    [Fact(DisplayName = "ai-proxy: (schema) requires all of [config.auth.param_name] and [config.auth.param_value] and [config.auth.param_location] to be set")]
    public void Param_auth_is_mutually_required()
    {
        var rejected = Validate($$"""{"route_type":"llm/v1/chat","auth":{"param_name":"apikey","param_value":"key"},{{OpenAiModel}}}""");
        var accepted = Validate($$"""{"route_type":"llm/v1/chat","auth":{"param_name":"apikey","param_value":"key","param_location":"query"},{{OpenAiModel}}}""");

        Assert.False(rejected.IsValid);
        Assert.Equal("all or none of these fields must be set: 'auth.param_name', 'auth.param_value', 'auth.param_location'", EntityError(rejected));
        Assert.Null(accepted.Errors);
        Assert.True(accepted.IsValid);
    }

    [Fact(DisplayName = "ai-proxy: (schema) requires all auth parameters set in order to use both header and param types")]
    public void Header_and_param_auth_together()
    {
        var result = Validate($$"""{"route_type":"llm/v1/chat","auth":{"param_name":"apikey","param_value":"key","param_location":"query","header_name":"Authorization","header_value":"Bearer token"},{{OpenAiModel}}}""");

        Assert.Null(result.Errors);
        Assert.True(result.IsValid);
    }

    [Theory(DisplayName = "ai-proxy: (schema) bedrock and gemini models can not support auth.allow_override")]
    [InlineData("bedrock")]
    [InlineData("gemini")]
    public void Native_providers_reject_allow_override(string provider)
    {
        var result = Validate($$$$"""{"route_type":"llm/v1/chat","auth":{"param_name":"apikey","param_value":"key","param_location":"query","header_name":"Authorization","header_value":"Bearer token","allow_override":true},"model":{"name":"{{{{provider}}}}","provider":"{{{{provider}}}}","options":{"max_tokens":256,"temperature":1.0,"upstream_url":"http://nowhere"}}}""");

        Assert.False(result.IsValid);
        Assert.NotNull(result.Errors);
    }

    private static PluginValidation Validate(string config) => PluginConfigValidator.Validate(_definition, config);

    private static string? EntityError(PluginValidation result) => result.ConfigError("@entity")?[0]?.GetValue<string>();
}

using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Requests;

public sealed class LlmModelTemplatesTests
{
    private static readonly FakeRequestValues _request = new();

    [Fact(DisplayName = "ai-proxy: (unit) resolves referenceable plugin configuration from request context")]
    public void Resolves_templates_from_the_request()
    {
        var model = new LlmModelConfig
        {
            Name = "$(headers.from_header_1)",
            Provider = "azure",
            Options = new LlmModelOptions
            {
                MaxTokens = 256,
                Temperature = 1.0,
                AzureInstance = "$(uri_captures.uri_cap_1)",
                AzureDeploymentId = "$(headers.from_header_1)",
                AzureApiVersion = "$(query_params.arg_1)",
                UpstreamUrl = "https://$(uri_captures.uri_cap_1).example.com",
                Bedrock = new LlmBedrockOptions { AwsRegion = "$(uri_captures.uri_cap_1)" },
            },
        };

        var result = LlmModelTemplates.Resolve(model, _request);

        Assert.Null(result.Error);
        Assert.Equal("header_value_here_1", result.Value!.Name);
        Assert.Equal(new LlmModelOptions
        {
            MaxTokens = 256,
            Temperature = 1,
            AzureInstance = "cap_value_here_1",
            AzureDeploymentId = "header_value_here_1",
            AzureApiVersion = "arg_value_here_1",
            UpstreamUrl = "https://cap_value_here_1.example.com",
            Bedrock = new LlmBedrockOptions { AwsRegion = "cap_value_here_1" },
        }, result.Value.Options);
    }

    [Fact(DisplayName = "ai-proxy: (unit) resolves referenceable model name from request context")]
    public void Resolves_the_model_name()
    {
        var model = new LlmModelConfig
        {
            Name = "$(uri_captures.uri_cap_2)",
            Provider = "azure",
            Options = new LlmModelOptions { MaxTokens = 256, Temperature = 1.0, AzureInstance = "string-1", AzureDeploymentId = "string-2", AzureApiVersion = "string-3" },
        };

        var result = LlmModelTemplates.Resolve(model, _request);

        Assert.Null(result.Error);
        Assert.Equal("cap_value_here_2", result.Value!.Name);
    }

    [Theory(DisplayName = "ai-proxy: (unit) returns appropriate error when referenceable plugin configuration is missing from request context")]
    [InlineData("$(uri_captures.uri_cap_3)", null, "uri_captures key uri_cap_3 was not provided")]
    [InlineData("$(uri_captures.uri_cap_1)", "$(uri_captures.uri_cap_3)", "uri_captures key uri_cap_3 was not provided")]
    [InlineData("$(uri_captures_uri_cap_1)", null, "cannot parse expression for field '$(uri_captures_uri_cap_1)'")]
    public void Reports_missing_values(string azureInstance, string? awsRegion, string error)
    {
        var model = new LlmModelConfig
        {
            Name = "gpt-3.5-turbo",
            Provider = "azure",
            Options = new LlmModelOptions
            {
                MaxTokens = 256,
                Temperature = 1.0,
                AzureInstance = azureInstance,
                AzureDeploymentId = "$(headers.from_header_1)",
                AzureApiVersion = "$(query_params.arg_1)",
                Bedrock = awsRegion is null ? null : new LlmBedrockOptions { AwsRegion = awsRegion },
            },
        };

        Assert.Equal(error, LlmModelTemplates.Resolve(model, _request).Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) an unknown template source is not supported")]
    public void Rejects_unknown_sources()
    {
        var model = new LlmModelConfig { Name = "$(cookies.session)", Provider = "openai" };

        Assert.Equal("source 'cookies' is not supported", LlmModelTemplates.Resolve(model, _request).Error);
    }
}

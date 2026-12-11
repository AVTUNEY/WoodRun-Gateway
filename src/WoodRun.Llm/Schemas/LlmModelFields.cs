using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Llm.Schemas;

internal static class LlmModelFields
{
    public const string DefaultAzureApiVersion = "2023-05-15";

    private const string UpstreamPathDeprecation = "llm: config.model.options.upstream_path is deprecated, please use config.model.options.upstream_url instead";

    private static FieldDefinition Options { get; } = new()
    {
        Name = "options",
        Type = FieldType.Record,
        Required = false,
        Description = "Key/value settings for the model",
        Fields =
        [
            new() { Name = "max_tokens", Type = FieldType.Integer, Required = false, Description = "Defines the max_tokens, if using chat or completion models." },
            new() { Name = "input_cost", Type = FieldType.Number, Required = false, Gt = 0, Description = "Defines the cost per 1M tokens in your prompt." },
            new() { Name = "output_cost", Type = FieldType.Number, Required = false, Gt = 0, Description = "Defines the cost per 1M tokens in the output of the AI." },
            new() { Name = "temperature", Type = FieldType.Number, Required = false, Between = new NumberRange(0.0, 5.0), Description = "Defines the matching temperature, if using chat or completion models." },
            new() { Name = "top_p", Type = FieldType.Number, Required = false, Between = new NumberRange(0, 1), Description = "Defines the top-p probability mass, if supported." },
            new() { Name = "top_k", Type = FieldType.Integer, Required = false, Between = new NumberRange(0, 500), Description = "Defines the top-k most likely tokens, if supported." },
            Text("anthropic_version", "Defines the schema/API version, if using Anthropic provider."),
            Text("azure_instance", "Instance name for Azure OpenAI hosted models."),
            Text("azure_api_version", "'api-version' for Azure OpenAI instances.") with { Default = DefaultAzureApiVersion },
            Text("azure_deployment_id", "Deployment ID for Azure OpenAI instances."),
            Text("llama2_format", "If using llama2 provider, select the upstream message format.") with { OneOf = ["raw", "openai", "ollama"] },
            Text("mistral_format", "If using mistral provider, select the upstream message format.") with { OneOf = ["openai", "ollama"] },
            NetworkTypedefs.Url with { Name = "upstream_url", Required = false, Description = "Manually specify or override the full URL to the AI operation endpoints, when calling (self-)hosted models, or for running via a private endpoint." },
            Text("upstream_path", "Manually specify or override the AI operation path, used when e.g. using the 'preserve' route_type.") with
            {
                Deprecation = new Deprecation { Message = UpstreamPathDeprecation, RemovalInVersion = "4.0" },
            },
            LlmProviderOptionFields.Gemini,
            LlmProviderOptionFields.Bedrock,
            LlmProviderOptionFields.Huggingface,
        ],
    };

    public static FieldDefinition Record { get; } = new()
    {
        Name = "model",
        Type = FieldType.Record,
        Required = true,
        Fields =
        [
            new() { Name = "provider", Type = FieldType.String, Required = true, OneOf = [.. LlmProviders.All.Select(static provider => (Literal)provider)], Description = "AI provider request format - WoodRun translates requests to and from the specified backend compatible formats." },
            new() { Name = "name", Type = FieldType.String, Required = false, Description = "Model name to execute." },
            Options,
        ],
    };

    private static FieldDefinition Text(string name, string description) =>
        new() { Name = name, Type = FieldType.String, Required = false, Description = description };
}

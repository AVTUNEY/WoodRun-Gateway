using WoodRun.Llm.Adapters;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Ai;

internal static class AiPluginFields
{
    public static FieldDefinition MaxRequestBodySize { get; } = new()
    {
        Name = "max_request_body_size",
        Type = FieldType.Integer,
        Default = AiPluginConfig.DefaultMaxRequestBodySize,
        Gt = 0,
        Description = "max allowed body size allowed to be introspected",
    };

    public static FieldDefinition LlmFormat { get; } = new()
    {
        Name = "llm_format",
        Type = FieldType.String,
        Default = LlmFormatAdapterRegistry.OpenAiFormat,
        Required = false,
        OneOf = [LlmFormatAdapterRegistry.OpenAiFormat, LlmProviders.Bedrock, LlmProviders.Gemini],
        Description = "LLM input and output format and schema to use",
    };
}

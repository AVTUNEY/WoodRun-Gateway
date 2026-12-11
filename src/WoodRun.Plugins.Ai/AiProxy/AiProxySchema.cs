using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiProxy;

internal static class AiProxySchema
{
    public const string Name = "ai-proxy";
    public const string OpenAiFormat = "openai";

    private const string LlmFormatField = "config.llm_format";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            LlmSchema.Config(Fields),
        ],
        EntityChecks =
        [
            new ConditionalCheck
            {
                IfField = LlmFormatField,
                IfMatch = new FieldDefinition { OneOf = [LlmProviders.Bedrock, LlmProviders.Gemini] },
                ThenField = "config.route_type",
                ThenMatch = new FieldDefinition { Eq = LlmRouteTypes.Chat },
                ThenErr = "native provider options in llm_format can only be used with the 'llm/v1/chat' route_type",
            },
            NativeFormatProvider(LlmProviders.Bedrock),
            NativeFormatProvider(LlmProviders.Gemini),
        ],
    };

    private static IReadOnlyList<FieldDefinition> Fields =>
    [
        new() { Name = "response_streaming", Type = FieldType.String, Required = false, Default = AiPluginConfig.AllowStreaming, OneOf = ["allow", "deny", "always"], Description = "Whether to 'optionally allow', 'deny', or 'always' (force) the streaming of answers via server sent events." },
        new() { Name = "max_request_body_size", Type = FieldType.Integer, Default = AiPluginConfig.DefaultMaxRequestBodySize, Gt = 0, Description = "max allowed body size allowed to be introspected" },
        new() { Name = "model_name_header", Type = FieldType.Boolean, Default = true, Description = "Display the model name selected in the X-WoodRun-LLM-Model response header" },
        new() { Name = "llm_format", Type = FieldType.String, Default = OpenAiFormat, Required = false, OneOf = [OpenAiFormat, LlmProviders.Bedrock, LlmProviders.Gemini], Description = "LLM input and output format and schema to use" },
    ];

    private static ConditionalCheck NativeFormatProvider(string format) => new()
    {
        IfField = LlmFormatField,
        IfMatch = new FieldDefinition { Eq = format },
        ThenField = "config.model.provider",
        ThenMatch = new FieldDefinition { Eq = format },
        ThenErr = string.Concat("native llm_format '", format, "' can only be used with the '", format, "' model.provider"),
    };
}

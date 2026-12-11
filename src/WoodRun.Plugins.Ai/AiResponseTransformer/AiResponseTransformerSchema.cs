using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal static class AiResponseTransformerSchema
{
    public const string Name = "ai-response-transformer";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    AiTransformerFields.Prompt("Use this prompt to tune the LLM system/assistant message for the returning proxy response (from the upstream), adn what response format you are expecting."),
                    AiTransformerFields.ExtractPattern("Defines the regular expression that must match to indicate a successful AI transformation at the response phase. The first match will be set as the returning body. If the AI service's response doesn't match this pattern, a failure is returned to the client."),
                    new FieldDefinition
                    {
                        Name = "parse_llm_response_json_instructions",
                        Type = FieldType.Boolean,
                        Required = true,
                        Default = false,
                        Description = "Set true to read specific response format from the LLM, and accordingly set the status code / body / headers that proxy back to the client. You need to engineer your LLM prompt to return the correct format, see plugin docs 'Overview' page for usage instructions.",
                    },
                    .. AiTransformerFields.Shared,
                ],
            },
        ],
        EntityChecks = AiTransformerFields.EntityChecks,
    };
}

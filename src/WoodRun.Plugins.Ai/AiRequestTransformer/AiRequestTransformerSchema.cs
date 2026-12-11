using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiRequestTransformer;

internal static class AiRequestTransformerSchema
{
    public const string Name = "ai-request-transformer";

    public static SchemaDefinition Definition { get; } = new()
    {
        Name = Name,
        Fields =
        [
            CommonTypedefs.ProtocolsHttp with { Name = "protocols" },
            CommonTypedefs.NoConsumer with { Name = "consumer" },
            new FieldDefinition
            {
                Name = "config",
                Type = FieldType.Record,
                Fields =
                [
                    AiTransformerFields.Prompt("Use this prompt to tune the LLM system/assistant message for the incoming proxy request (from the client), and what you are expecting in return."),
                    AiTransformerFields.ExtractPattern("Defines the regular expression that must match to indicate a successful AI transformation at the request phase. The first match will be set as the outgoing body. If the AI service's response doesn't match this pattern, it is marked as a failure."),
                    .. AiTransformerFields.Shared,
                ],
            },
        ],
        EntityChecks = AiTransformerFields.EntityChecks,
    };
}

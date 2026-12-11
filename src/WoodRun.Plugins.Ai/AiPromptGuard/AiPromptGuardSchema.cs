using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal static class AiPromptGuardSchema
{
    public const string Name = "ai-prompt-guard";

    private const int MaximumPatterns = 10;
    private const int MaximumPatternLength = 500;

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
                    Patterns("allow_patterns", "Array of valid regex patterns, or valid questions from the 'user' role in chat."),
                    Patterns("deny_patterns", "Array of invalid regex patterns, or invalid questions from the 'user' role in chat."),
                    Flag("allow_all_conversation_history", "If true, will ignore all previous chat prompts from the conversation history."),
                    AiPluginFields.MaxRequestBodySize,
                    Flag("match_all_roles", "If true, will match all roles in addition to 'user' role in conversation history."),
                    AiPluginFields.LlmFormat,
                ],
            },
        ],
        EntityChecks =
        [
            new AtLeastOneOfCheck(["config.allow_patterns", "config.deny_patterns"]),
            new ConditionalCheck
            {
                IfField = "config.match_all_roles",
                IfMatch = new FieldDefinition { Eq = true },
                ThenField = "config.allow_all_conversation_history",
                ThenMatch = new FieldDefinition { Eq = false },
            },
        ],
    };

    private static FieldDefinition Patterns(string name, string description) => new()
    {
        Name = name,
        Description = description,
        Type = FieldType.Array,
        Required = false,
        LenMax = MaximumPatterns,
        Elements = new FieldDefinition { Type = FieldType.String, LenMin = 1, LenMax = MaximumPatternLength },
    };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Description = description, Type = FieldType.Boolean, Required = true, Default = false };
}

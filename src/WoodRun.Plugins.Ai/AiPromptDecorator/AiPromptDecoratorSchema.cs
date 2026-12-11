using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal static class AiPromptDecoratorSchema
{
    public const string Name = "ai-prompt-decorator";
    public const string SystemRole = "system";

    private const int MaximumMessages = 15;
    private const int MaximumContentLength = 500;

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
                Fields = [Prompts, AiPluginFields.MaxRequestBodySize, AiPluginFields.LlmFormat],
            },
        ],
        EntityChecks = [new AtLeastOneOfCheck(["config.prompts.prepend", "config.prompts.append"])],
    };

    private static FieldDefinition Prompt => new()
    {
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            new() { Name = "role", Type = FieldType.String, Required = true, OneOf = [SystemRole, "assistant", "user"], Default = SystemRole },
            new() { Name = "content", Type = FieldType.String, Required = true, LenMin = 1, LenMax = MaximumContentLength },
        ],
    };

    private static FieldDefinition Prompts => new()
    {
        Name = "prompts",
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            Messages("prepend", "Insert chat messages at the beginning of the chat message array. This array preserves exact order when adding messages."),
            Messages("append", "Insert chat messages at the end of the chat message array. This array preserves exact order when adding messages."),
        ],
    };

    private static FieldDefinition Messages(string name, string description) => new()
    {
        Name = name,
        Type = FieldType.Array,
        Description = description,
        Elements = Prompt,
        Required = false,
        LenMax = MaximumMessages,
    };
}

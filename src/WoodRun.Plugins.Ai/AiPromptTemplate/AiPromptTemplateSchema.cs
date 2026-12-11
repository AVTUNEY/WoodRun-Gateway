using WoodRun.Schema.Definitions;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal static class AiPromptTemplateSchema
{
    public const string Name = "ai-prompt-template";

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
                    new FieldDefinition { Name = "templates", Description = "Array of templates available to the request context.", Type = FieldType.Array, Elements = Template, Required = true },
                    Flag("allow_untemplated_requests", true, "Set true to allow requests that don't call or match any template."),
                    Flag("log_original_request", false, "Set true to add the original request to the WoodRun log plugin(s) output."),
                    AiPluginFields.MaxRequestBodySize,
                ],
            },
        ],
    };

    private static FieldDefinition Template => new()
    {
        Type = FieldType.Record,
        Required = true,
        Fields =
        [
            new() { Name = "name", Type = FieldType.String, Description = "Unique name for the template, can be called with `{template://NAME}`", Required = true },
            new() { Name = "template", Type = FieldType.String, Description = "Template string for this request, supports mustache-style `{{placeholders}}`", Required = true },
        ],
    };

    private static FieldDefinition Flag(string name, bool value, string description) =>
        new() { Name = name, Description = description, Type = FieldType.Boolean, Required = true, Default = value };
}

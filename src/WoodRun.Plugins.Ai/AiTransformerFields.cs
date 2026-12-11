using WoodRun.Llm.Schemas;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;
using WoodRun.Schema.Typedefs;

namespace WoodRun.Plugins.Ai;

internal static class AiTransformerFields
{
    public const int DefaultHttpTimeout = 60000;

    public static IReadOnlyList<FieldDefinition> Shared { get; } =
    [
        new() { Name = "http_timeout", Type = FieldType.Integer, Required = true, Default = DefaultHttpTimeout, Description = "Timeout in milliseconds for the AI upstream service." },
        new() { Name = "https_verify", Type = FieldType.Boolean, Required = true, Default = true, Description = "Verify the TLS certificate of the AI upstream service." },
        AiPluginFields.MaxRequestBodySize,
        NetworkTypedefs.Host with { Name = "http_proxy_host" },
        CommonTypedefs.Port with { Name = "http_proxy_port" },
        NetworkTypedefs.Host with { Name = "https_proxy_host" },
        CommonTypedefs.Port with { Name = "https_proxy_port" },
        LlmSchema.Record("llm"),
    ];

    public static IReadOnlyList<EntityCheck> EntityChecks { get; } =
    [
        new ConditionalCheck
        {
            IfField = "config.llm.route_type",
            IfMatch = new FieldDefinition { NotOneOf = [LlmRouteTypes.Chat] },
            ThenField = "config.llm.route_type",
            ThenMatch = new FieldDefinition { Eq = LlmRouteTypes.Chat },
            ThenErr = "'config.llm.route_type' must be 'llm/v1/chat' for AI transformer plugins",
        },
        new MutuallyRequiredCheck(["config.http_proxy_host", "config.http_proxy_port"]),
        new MutuallyRequiredCheck(["config.https_proxy_host", "config.https_proxy_port"]),
    ];

    public static FieldDefinition Prompt(string description) => new() { Name = "prompt", Type = FieldType.String, Required = true, Description = description };

    public static FieldDefinition ExtractPattern(string description) =>
        new() { Name = "transformation_extract_pattern", Type = FieldType.String, Required = false, Description = description };
}

using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Llm.Schemas;

public static class LlmSchema
{
    private const string ProviderField = "model.provider";

    public static FieldDefinition RouteType { get; } = new()
    {
        Name = "route_type",
        Type = FieldType.String,
        Required = true,
        OneOf = [LlmRouteTypes.Chat, LlmRouteTypes.Completions, LlmRouteTypes.Preserve],
        Description = "The model's operation implementation, for this provider. Set to `preserve` to pass through without transformation.",
    };

    public static IReadOnlyList<FieldDefinition> Fields { get; } =
        [RouteType, LlmAuthFields.Record, LlmModelFields.Record, LlmLoggingFields.Record];

    public static IReadOnlyList<EntityCheck> EntityChecks { get; } =
    [
        new ConditionalCheck
        {
            IfField = ProviderField,
            IfMatch = new FieldDefinition { OneOf = [LlmProviders.Bedrock, LlmProviders.Gemini] },
            ThenField = "auth.allow_override",
            ThenMatch = new FieldDefinition { Eq = false },
            ThenErr = "bedrock and gemini only support auth.allow_override = false",
        },
        new MutuallyRequiredCheck(["auth.header_name", "auth.header_value"]),
        new MutuallyRequiredCheck(["auth.param_name", "auth.param_value", "auth.param_location"]),
        RequireOption(LlmProviders.Llama2, "model.options.llama2_format", "must set %s for llama2 provider"),
        RequireOption(LlmProviders.Mistral, "model.options.mistral_format", "must set %s for mistral provider"),
        RequireOption(LlmProviders.Anthropic, "model.options.anthropic_version", "must set %s for anthropic provider"),
        RequireOption(LlmProviders.Azure, "model.options.azure_instance", "must set %s for azure provider"),
        RequireOption(LlmProviders.Azure, "model.options.azure_api_version", "must set %s for azure provider"),
        RequireOption(LlmProviders.Azure, "model.options.azure_deployment_id", "must set %s for azure provider"),
        RequireOption(LlmProviders.Llama2, "model.options.upstream_url", "must set %s for self-hosted providers/models"),
        new CustomEntityCheck(["route_type", "model", "logging"], CheckStatisticsSupport),
    ];

    public static FieldDefinition Config(params IReadOnlyList<FieldDefinition> extraFields) => new()
    {
        Name = "config",
        Type = FieldType.Record,
        Fields = [.. Fields, .. extraFields],
        EntityChecks = EntityChecks,
    };

    public static FieldDefinition Record(string name) => new()
    {
        Name = name,
        Type = FieldType.Record,
        Fields = Fields,
        EntityChecks = EntityChecks,
    };

    private static ConditionalAtLeastOneOfCheck RequireOption(string provider, string option, string error) => new()
    {
        IfField = ProviderField,
        IfMatch = new FieldDefinition { OneOf = [provider] },
        ThenAtLeastOneOf = [option],
        ThenErr = error,
    };

    private static CheckResult CheckStatisticsSupport(JsonObject entity)
    {
        var statistics = entity["logging"]?["log_statistics"]?.GetValue<bool>() ?? false;
        var routeType = entity["route_type"]?.GetValue<string>();
        var provider = entity["model"]?["provider"]?.GetValue<string>();
        if (statistics && routeType == LlmRouteTypes.Completions && provider == LlmProviders.Anthropic)
        {
            return CheckResult.Fail(string.Concat(provider, " does not support statistics when route_type is ", routeType));
        }

        return CheckResult.Ok;
    }
}

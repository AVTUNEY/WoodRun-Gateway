using WoodRun.Schema.Definitions;

namespace WoodRun.Llm.Schemas;

internal static class LlmLoggingFields
{
    public static FieldDefinition Record { get; } = new()
    {
        Name = "logging",
        Type = FieldType.Record,
        Required = true,
        Fields =
        [
            new() { Name = "log_statistics", Type = FieldType.Boolean, Required = true, Default = false, Description = "If enabled and supported by the driver, will add model usage and token metrics into the WoodRun log plugin(s) output." },
            new() { Name = "log_payloads", Type = FieldType.Boolean, Required = true, Default = false, Description = "If enabled, will log the request and response body into the WoodRun log plugin(s) output." },
        ],
    };
}

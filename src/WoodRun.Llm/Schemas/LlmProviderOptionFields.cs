using WoodRun.Schema.Definitions;
using WoodRun.Schema.EntityChecks;

namespace WoodRun.Llm.Schemas;

internal static class LlmProviderOptionFields
{
    public static FieldDefinition Gemini { get; } = new()
    {
        Name = "gemini",
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            Text("api_endpoint", "If running Gemini on Vertex, specify the regional API endpoint (hostname only)."),
            Text("project_id", "If running Gemini on Vertex, specify the project ID."),
            Text("location_id", "If running Gemini on Vertex, specify the location ID."),
        ],
        EntityChecks = [new MutuallyRequiredCheck(["api_endpoint", "project_id", "location_id"])],
    };

    public static FieldDefinition Bedrock { get; } = new()
    {
        Name = "bedrock",
        Type = FieldType.Record,
        Required = false,
        Fields = [Text("aws_region", "If using AWS providers (Bedrock) you can override the `AWS_REGION` environment variable by setting this option.")],
    };

    public static FieldDefinition Huggingface { get; } = new()
    {
        Name = "huggingface",
        Type = FieldType.Record,
        Required = false,
        Fields =
        [
            Flag("use_cache", "Use the cache layer on the inference API"),
            Flag("wait_for_model", "Wait for the model if it is not ready"),
        ],
    };

    private static FieldDefinition Text(string name, string description) =>
        new() { Name = name, Type = FieldType.String, Required = false, Description = description };

    private static FieldDefinition Flag(string name, string description) =>
        new() { Name = name, Type = FieldType.Boolean, Required = false, Description = description };
}

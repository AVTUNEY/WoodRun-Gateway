using System.Text.Json.Serialization;

namespace WoodRun.Llm.Schemas;

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(LlmConfig))]
internal sealed partial class LlmJsonContext : JsonSerializerContext;

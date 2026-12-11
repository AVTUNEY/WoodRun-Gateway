using System.Text.Json.Serialization.Metadata;

namespace WoodRun.Llm.Schemas;

public sealed record LlmConfig
{
    public static JsonTypeInfo<LlmConfig> JsonTypeInfo => LlmJsonContext.Default.LlmConfig;

    public string RouteType { get; init; } = LlmRouteTypes.Chat;

    public LlmAuthConfig? Auth { get; init; }

    public LlmModelConfig Model { get; init; } = new();

    public LlmLoggingConfig Logging { get; init; } = new();
}

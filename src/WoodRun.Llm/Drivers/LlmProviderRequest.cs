using System.Text.Json.Nodes;

namespace WoodRun.Llm.Drivers;

public sealed record LlmProviderRequest(JsonObject Body, string? ContentType);

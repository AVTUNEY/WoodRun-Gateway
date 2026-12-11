using System.Text.Json.Nodes;

namespace WoodRun.Llm.Client;

public sealed record LlmResponseInstructions(JsonNode? Headers, JsonNode? Body, JsonNode Status);

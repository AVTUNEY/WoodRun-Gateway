using System.Text.Json.Nodes;

namespace WoodRun.Pdk.Logging;

public sealed record SerializeValue(string Key, JsonNode? Value, SerializeMode Mode);

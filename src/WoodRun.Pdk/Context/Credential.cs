using System.Text.Json;

namespace WoodRun.Pdk.Context;

public sealed record Credential(string Id, string? ConsumerId, JsonElement Json);

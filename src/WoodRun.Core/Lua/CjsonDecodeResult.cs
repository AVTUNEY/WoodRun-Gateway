using System.Text.Json.Nodes;

namespace WoodRun.Core.Lua;

public sealed record CjsonDecodeResult(JsonNode? Value, string? Error)
{
    public bool IsValid => Error is null;
}

using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

public sealed record ProtoDecodeResult(JsonNode? Value, string? Error)
{
    public bool IsDecoded => Error is null;
}

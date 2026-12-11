using System.Text.Json.Nodes;

namespace WoodRun.Core.Storage;

public sealed record EntityStorageResult(JsonObject? Entity, string? Error)
{
    public static EntityStorageResult Nothing { get; } = new(null, null);

    public static EntityStorageResult Found(JsonObject? entity) => new(entity, null);

    public static EntityStorageResult Failed(string error) => new(null, error);
}

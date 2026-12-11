using System.Text.Json.Nodes;

namespace WoodRun.Schema.Definitions;

public sealed record TransformResult(JsonObject? Data, string? Error)
{
    public bool IsValid => Error is null && Data is not null;

    public static TransformResult Ok(JsonObject data) => new(data, null);

    public static TransformResult Fail(string error) => new(null, error);
}

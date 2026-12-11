using System.Text.Json.Nodes;

namespace WoodRun.Declarative.Parsing;

public sealed record UnserializeResult(JsonObject? Config, string? Hash, string? Error)
{
    public bool IsValid => Config is not null;

    public static UnserializeResult Ok(JsonObject config, string hash) => new(config, hash, null);

    public static UnserializeResult Fail(string error) => new(null, null, error);
}

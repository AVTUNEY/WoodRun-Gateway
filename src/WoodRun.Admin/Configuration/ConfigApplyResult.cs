using System.Text.Json.Nodes;

namespace WoodRun.Admin.Configuration;

internal sealed record ConfigApplyResult(bool IsLoaded, JsonObject Body)
{
    public static ConfigApplyResult Loaded(JsonObject entities) => new(true, entities);

    public static ConfigApplyResult Invalid(JsonObject error) => new(false, error);
}

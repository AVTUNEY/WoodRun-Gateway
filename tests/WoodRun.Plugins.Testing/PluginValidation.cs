using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Plugins.Testing;

public sealed record PluginValidation(JsonObject? Entity, ErrorTree? Errors)
{
    public bool IsValid => Entity is not null;

    public JsonNode? ConfigError(string? field = null)
    {
        var config = Errors?.ToJson()["config"];
        return field is null ? config : config?[field];
    }
}

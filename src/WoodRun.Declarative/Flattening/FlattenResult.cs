using System.Text.Json.Nodes;
using WoodRun.Schema.Errors;

namespace WoodRun.Declarative.Flattening;

internal sealed record FlattenResult(
    OrderedDictionary<string, OrderedDictionary<string, JsonObject>>? Entities,
    JsonObject? Meta,
    ErrorTree? Errors)
{
    public static FlattenResult Fail(ErrorTree errors) => new(null, null, errors);
}

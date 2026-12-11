using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal static class GrpcDeclarative
{
    public static string Config(params JsonObject[] services) =>
        new JsonObject { ["_format_version"] = "3.0", ["services"] = new JsonArray([.. services]) }.ToJsonString();

    public static JsonObject Service(string name, string url, params JsonObject[] routes) =>
        new() { ["name"] = name, ["url"] = url, ["routes"] = new JsonArray([.. routes]) };

    public static JsonObject Route(string name, JsonObject matching, JsonObject plugin)
    {
        var route = new JsonObject { ["name"] = name, ["plugins"] = new JsonArray(plugin) };
        foreach (var (key, value) in matching)
        {
            route[key] = value?.DeepClone();
        }

        return route;
    }

    public static JsonObject Plugin(string name, JsonObject config) => new() { ["name"] = name, ["config"] = config };
}

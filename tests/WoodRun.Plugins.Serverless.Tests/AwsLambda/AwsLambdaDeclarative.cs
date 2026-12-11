using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal static class AwsLambdaDeclarative
{
    public static JsonObject Plugin(int port, string functionName, string? extra = null)
    {
        var config = new JsonObject
        {
            ["port"] = port,
            ["aws_key"] = "mock-key",
            ["aws_secret"] = "mock-secret",
            ["aws_region"] = "us-east-1",
            ["function_name"] = functionName,
        };
        foreach (var (name, value) in extra is null ? [] : JsonNode.Parse(extra)!.AsObject())
        {
            config[name] = value?.DeepClone();
        }

        return config;
    }

    public static JsonObject Without(this JsonObject config, params string[] fields)
    {
        foreach (var field in fields)
        {
            config.Remove(field);
        }

        return config;
    }

    public static string Config(params (string Host, JsonObject Plugin)[] routes) => Config("aws-lambda", routes);

    public static string Config(string pluginName, params (string Host, JsonObject Plugin)[] routes)
    {
        var routeList = new JsonArray();
        var index = 0;
        foreach (var (host, plugin) in routes)
        {
            routeList.Add(new JsonObject
            {
                ["name"] = "route-" + index++,
                ["hosts"] = new JsonArray(host),
                ["protocols"] = new JsonArray("http", "https"),
                ["plugins"] = new JsonArray(new JsonObject { ["name"] = pluginName, ["config"] = plugin }),
            });
        }

        return new JsonObject { ["_format_version"] = "3.0", ["routes"] = routeList }.ToJsonString();
    }
}

using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaRequestHeaders
{
    private const int MaximumHeaders = 100;

    public static JsonObject Read(PluginContext context)
    {
        var headers = new JsonObject();
        var count = 0;
        foreach (var (name, values) in context.Request.Headers)
        {
            foreach (var value in values)
            {
                if (count++ >= MaximumHeaders)
                {
                    return headers;
                }

                LuaArgs.Add(headers, name.ToLowerInvariant(), value);
            }
        }

        return headers;
    }
}

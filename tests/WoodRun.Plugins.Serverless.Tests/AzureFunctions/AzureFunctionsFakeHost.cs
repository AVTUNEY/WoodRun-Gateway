using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AzureFunctions;

internal static class AzureFunctionsFakeHost
{
    public static Task<ServerlessKestrel> StartAsync() => ServerlessKestrel.StartAsync(EchoAsync, tls: false);

    private static async Task EchoAsync(HttpContext context)
    {
        using var reader = new StreamReader(context.Request.Body);
        var body = await reader.ReadToEndAsync(context.RequestAborted);
        var headers = new JsonObject();
        foreach (var (name, values) in context.Request.Headers)
        {
            headers[name] = values.ToString();
        }

        var query = new JsonObject();
        foreach (var (name, values) in context.Request.Query)
        {
            query[name] = values.ToString();
        }

        var echo = new JsonObject
        {
            ["query_args"] = query,
            ["uri"] = context.Request.Path.Value + context.Request.QueryString.Value,
            ["method"] = context.Request.Method,
            ["headers"] = headers,
            ["body"] = body.Length == 0 ? null : body,
            ["status"] = 200,
        };
        await context.Response.WriteAsync(echo.ToJsonString() + "\n", context.RequestAborted);
    }
}

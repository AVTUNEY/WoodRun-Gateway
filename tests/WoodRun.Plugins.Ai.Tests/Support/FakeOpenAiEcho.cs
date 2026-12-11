using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeOpenAiEcho
{
    public static Task ReplyAsync(HttpContext context, RecordedRequest request)
    {
        var headers = new JsonObject();
        foreach (var (name, value) in request.Headers)
        {
            headers[name] = value;
        }

        var echo = new JsonObject
        {
            ["method"] = context.Request.Method,
            ["uri"] = request.Path + request.Query,
            ["headers"] = headers,
            ["post_data"] = new JsonObject { ["text"] = request.Body, ["params"] = Params(request) },
        };
        return context.Response.WriteAsync(echo.ToJsonString(), context.RequestAborted);
    }

    private static JsonNode? Params(RecordedRequest request)
    {
        if (request.Headers.GetValueOrDefault("content-type")?.StartsWith("application/json", StringComparison.Ordinal) != true)
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(request.Body);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

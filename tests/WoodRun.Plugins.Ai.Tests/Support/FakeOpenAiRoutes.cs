using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeOpenAiRoutes
{
    private const string Chat = "openai/llm-v1-chat/responses/";
    private const string Completions = "openai/llm-v1-completions/responses/";

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/llm/v1/chat/good" => AuthorizedAsync(context, request, Chat, "good.json"),
        "/llm/v1/chat/bad_upstream_response" => HeaderAuthorizedAsync(context, request, Chat, "bad_upstream_response.json"),
        "/llm/v1/chat/bad_request" => FileAsync(context, 400, Chat + "bad_request.json"),
        "/llm/v1/chat/internal_server_error" => HtmlErrorAsync(context),
        "/llm/v1/completions/good" => AuthorizedAsync(context, request, Completions, "good.json"),
        "/llm/v1/completions/bad_request" => FileAsync(context, 400, Completions + "bad_request.json"),
        "/llm/v1/embeddings/good" => EmbeddingsAsync(context, request),
        "/v1/chat/completions" => FakeOpenAiEncoding.ReplyAsync(context, request),
        _ when request.Path.StartsWith("/openai/llm/v1/chat/", StringComparison.Ordinal) => FakeOpenAiStreams.ReplyAsync(context, request),
        _ => FakeOpenAiTransformerRoutes.ReplyAsync(context, request),
    };

    public static bool IsAuthorized(RecordedRequest request)
    {
        var body = Parse(request.Body);
        return request.Headers.GetValueOrDefault("authorization") == "Bearer openai-key"
            || Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(request.Query).TryGetValue("apikey", out var key) && key == "openai-key"
            || body?["apikey"]?.GetValue<string>() == "openai-key";
    }

    public static async Task FileAsync(HttpContext context, int status, string? fixture)
    {
        context.Response.StatusCode = status;
        if (fixture is not null)
        {
            await context.Response.WriteAsync(AiFixtures.Text(fixture), context.RequestAborted);
        }
    }

    public static JsonObject? Parse(string body)
    {
        try
        {
            return JsonNode.Parse(body) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Task AuthorizedAsync(HttpContext context, RecordedRequest request, string folder, string good)
    {
        if (!IsAuthorized(request))
        {
            return FileAsync(context, 401, folder + "unauthorized.json");
        }

        var body = Parse(request.Body);
        var invalid = body is null || (body.TryGetPropertyValue("messages", out var messages) && messages is null);
        return FileAsync(context, invalid ? 400 : 200, folder + (invalid ? "bad_request.json" : good));
    }

    private static Task HeaderAuthorizedAsync(HttpContext context, RecordedRequest request, string folder, string good) =>
        request.Headers.GetValueOrDefault("authorization") == "Bearer openai-key"
            ? FileAsync(context, 200, folder + good)
            : FileAsync(context, 401, folder + "unauthorized.json");

    private static Task HtmlErrorAsync(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        return FileAsync(context, 500, Chat + "internal_server_error.html");
    }

    private static Task EmbeddingsAsync(HttpContext context, RecordedRequest request)
    {
        if (!IsAuthorized(request))
        {
            return FileAsync(context, 401, Chat + "unauthorized.json");
        }

        var body = Parse(request.Body);
        var matches = body?["input"]?.GetValue<string>() == "The food was delicious and the waiter" && body["model"]?.GetValue<string>() == "text-embedding-ada-002";
        return FileAsync(context, 200, matches ? "openai/llm-v1-embeddings/responses/good.json" : null);
    }
}

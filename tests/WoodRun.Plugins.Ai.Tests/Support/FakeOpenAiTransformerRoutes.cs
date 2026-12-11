using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeOpenAiTransformerRoutes
{
    public const string EchoPath = "/echo";

    private const string Transformer = "openai/request-transformer/";
    private const string ChatPrefix = "/chat/";

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/flat" => FakeOpenAiRoutes.FileAsync(context, 200, Transformer + "response-in-json.json"),
        "/geminiflat" => FakeOpenAiRoutes.FileAsync(context, 200, "gemini/request-transformer/response-in-json.json"),
        "/badrequest" => FakeOpenAiRoutes.FileAsync(context, 400, "openai/llm-v1-chat/responses/bad_request.json"),
        "/failssafety" => FakeOpenAiRoutes.FileAsync(context, 200, "gemini/llm-v1-chat/responses/fails_safety.json"),
        "/internalservererror" => HtmlErrorAsync(context),
        "/instructions" => FakeOpenAiRoutes.FileAsync(context, 200, Transformer + "response-with-instructions.json"),
        "/badinstructions" => FakeOpenAiRoutes.FileAsync(context, 200, Transformer + "response-with-bad-instructions.json"),
        "/not-json" => FakeOpenAiRoutes.FileAsync(context, 200, Transformer + "response-not-json.json"),
        _ when request.Path.StartsWith(ChatPrefix, StringComparison.Ordinal) => ProviderChatAsync(context, request, request.Path[ChatPrefix.Length..]),
        _ when request.Path.StartsWith(EchoPath, StringComparison.Ordinal) => FakeOpenAiEcho.ReplyAsync(context, request),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task ProviderChatAsync(HttpContext context, RecordedRequest request, string provider)
    {
        var key = provider + "-key";
        var body = FakeOpenAiRoutes.Parse(request.Body);
        var authorized = request.Headers.GetValueOrDefault("authorization") == "Bearer " + key
            || Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(request.Query).TryGetValue("apikey", out var query) && query == key
            || body?["apikey"]?.GetValue<string>() == key;
        if (!authorized)
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, "openai/llm-v1-chat/responses/unauthorized.json");
        }

        var invalid = body is null || (body.TryGetPropertyValue("messages", out var messages) && messages is null);
        return invalid
            ? FakeOpenAiRoutes.FileAsync(context, 400, "openai/llm-v1-chat/responses/bad_request.json")
            : FakeOpenAiRoutes.FileAsync(context, 200, provider + "/request-transformer/response-in-json.json");
    }

    private static Task HtmlErrorAsync(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        return FakeOpenAiRoutes.FileAsync(context, 500, "openai/llm-v1-chat/responses/internal_server_error.html");
    }
}

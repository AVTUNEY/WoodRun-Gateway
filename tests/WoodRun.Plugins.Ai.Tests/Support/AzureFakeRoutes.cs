using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AzureFakeRoutes
{
    private const string Chat = "openai/llm-v1-chat/responses/";
    private const string Completions = "openai/llm-v1-completions/responses/";

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/llm/v1/chat/good" => KeyAuthorizedAsync(context, request, Chat, "good.json"),
        "/llm/v1/chat/bad_upstream_response" => KeyAuthorizedAsync(context, request, Chat, "bad_upstream_response.json"),
        "/llm/v1/chat/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Chat + "bad_request.json"),
        "/llm/v1/chat/internal_server_error" => HtmlErrorAsync(context),
        "/llm/v1/completions/good" => KeyAuthorizedAsync(context, request, Completions, "good.json"),
        "/llm/v1/completions/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Completions + "bad_request.json"),
        "/openai/deployments/azure-other-instance/other/operation" => KeyAuthorizedAsync(context, request, Chat, "good.json"),
        "/override/path/completely" => KeyAuthorizedAsync(context, request, Chat, "good.json"),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task KeyAuthorizedAsync(HttpContext context, RecordedRequest request, string folder, string good)
    {
        if (request.Headers.GetValueOrDefault("api-key") != "azure-key")
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, folder + "unauthorized.json");
        }

        var body = FakeOpenAiRoutes.Parse(request.Body);
        var invalid = body is null || (body.TryGetPropertyValue("messages", out var messages) && messages is null);
        return FakeOpenAiRoutes.FileAsync(context, invalid ? 400 : 200, folder + (invalid ? "bad_request.json" : good));
    }

    private static Task HtmlErrorAsync(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        return FakeOpenAiRoutes.FileAsync(context, 500, Chat + "internal_server_error.html");
    }
}

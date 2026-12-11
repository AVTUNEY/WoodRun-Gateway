using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class HuggingfaceFakeRoutes
{
    private const string Chat = "huggingface/llm-v1-chat/responses/";
    private const string Completions = "huggingface/llm-v1-completions/responses/";

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/v1/chat/completions" => AuthorizedAsync(context, request, "messages", Chat),
        "/" => AuthorizedAsync(context, request, "prompt", Completions),
        "/model-loading/v1/chat/completions" => FakeOpenAiRoutes.FileAsync(context, 503, Chat + "bad_response_model_load.json"),
        "/model-timeout/v1/chat/completions" => FakeOpenAiRoutes.FileAsync(context, 504, Chat + "bad_response_timeout.json"),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task AuthorizedAsync(HttpContext context, RecordedRequest request, string promptField, string folder)
    {
        if (request.Headers.GetValueOrDefault("authorization") != "Bearer huggingface-key")
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, folder + "unauthorized.json");
        }

        var body = FakeOpenAiRoutes.Parse(request.Body);
        var invalid = body is null || (body.TryGetPropertyValue(promptField, out var prompt) && prompt is null);
        return FakeOpenAiRoutes.FileAsync(context, invalid ? 400 : 200, folder + (invalid ? "bad_request.json" : "good.json"));
    }
}

using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class MistralFakeRoutes
{
    public const string OllamaAnswer = """{"model":"mistral-tiny","created_at":"2024-01-15T08:13:38.876196Z","message":{"role":"assistant","content":"You cannot divide by zero."},"done":true,"prompt_eval_count":26,"eval_count":100}""";

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/v1/chat/completions" => AuthorizedAsync(context, request, "messages", "openai/llm-v1-chat/responses/", "mistral/llm-v1-chat/responses/good.json"),
        "/v1/completions" => AuthorizedAsync(context, request, "prompt", "openai/llm-v1-completions/responses/", "mistral/llm-v1-completions/responses/good.json"),
        "/api/chat" => OllamaAsync(context, request),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task AuthorizedAsync(HttpContext context, RecordedRequest request, string promptField, string errors, string good)
    {
        if (request.Headers.GetValueOrDefault("authorization") != "Bearer mistral-key")
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, errors + "unauthorized.json");
        }

        var body = FakeOpenAiRoutes.Parse(request.Body);
        var invalid = body is null || (body.TryGetPropertyValue(promptField, out var prompt) && prompt is null);
        return FakeOpenAiRoutes.FileAsync(context, invalid ? 400 : 200, invalid ? errors + "bad_request.json" : good);
    }

    private static async Task OllamaAsync(HttpContext context, RecordedRequest request)
    {
        var authorized = request.Headers.GetValueOrDefault("authorization") == "Bearer mistral-key";
        context.Response.StatusCode = authorized ? 200 : 401;
        await context.Response.WriteAsync(authorized ? OllamaAnswer : """{"error":"unauthorized"}""", context.RequestAborted);
    }
}

using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using WoodRun.Llm.Requests;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeCohereRoutes
{
    private const string Chat = "cohere/llm-v1-chat/responses/";
    private const string Completions = "cohere/llm-v1-completions/responses/";
    private const string Token = "Bearer cohere-key";
    private const string Key = "cohere-key";

    private static readonly string[] _events =
    [
        """{"is_finished":false,"event_type":"stream-start","generation_id":"3f41d0ea-0d9c-4ecd-990a-88ba46ede663"}""",
        """{"is_finished":false,"event_type":"text-generation","text":"1"}""",
        """{"is_finished":false,"event_type":"text-generation","text":" +"}""",
        """{"is_finished":false,"event_type":"text-generation","text":" 1"}""",
        """{"is_finished":false,"event_type":"text-generation","text":" ="}""",
        """{"is_finished":false,"event_type":"text-generation","text":" 2"}""",
        "{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\".\"}\n\n{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" This\"}",
        """{"is_finished":false,"event_type":"text-generation","text":" is"}""",
        """{"is_finished":false,"event_type":"text-generation","text":" the"}""",
        "{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" most\"}\n\n{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" basic\"}",
        "{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" example\"}\n\n{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" of\"}\n\n{\"is_finished\":false,\"event_type\":\"text-generation\",\"text\":\" addition\"}",
        """{"is_finished":false,"event_type":"text-generation","text":"."}""",
        """{"is_finished":true,"event_type":"stream-end","response":{"response_id":"4658c450-4755-4454-8f9e-a98dd376b9ad","text":"1 + 1 = 2. This is the most basic example of addition.","generation_id":"3f41d0ea-0d9c-4ecd-990a-88ba46ede663","chat_history":[{"role":"USER","message":"What is 1 + 1?"}],"meta":{"api_version":{"version":"1"},"billed_units":{"input_tokens":57,"output_tokens":123},"tokens":{"input_tokens":68,"output_tokens":123}}},"finish_reason":"COMPLETE"}""",
    ];

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/llm/v1/chat/good" => AuthorizedAsync(context, request, "message", Chat, "good.json"),
        "/llm/v1/chat/bad_upstream_response" => AuthorizedAsync(context, request, "message", Chat, "bad_upstream_response.json"),
        "/llm/v1/chat/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Chat + "bad_request.json"),
        "/llm/v1/chat/internal_server_error" => HtmlErrorAsync(context),
        "/llm/v1/completions/good" => AuthorizedAsync(context, request, "prompt", Completions, "good.json"),
        "/llm/v1/completions/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Completions + "bad_request.json"),
        "/cohere/llm/v1/chat/good" => StreamAsync(context, request),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task AuthorizedAsync(HttpContext context, RecordedRequest request, string requiredField, string folder, string good)
    {
        if (request.Headers.GetValueOrDefault("authorization") != Token)
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, folder + "unauthorized.json");
        }

        var valid = LuaJson.IsTruthy(FakeOpenAiRoutes.Parse(request.Body), requiredField);
        return FakeOpenAiRoutes.FileAsync(context, valid ? 200 : 400, folder + (valid ? good : "bad_request.json"));
    }

    private static Task HtmlErrorAsync(HttpContext context)
    {
        context.Response.ContentType = "text/html";
        return FakeOpenAiRoutes.FileAsync(context, 500, Chat + "internal_server_error.html");
    }

    private static async Task StreamAsync(HttpContext context, RecordedRequest request)
    {
        var body = FakeOpenAiRoutes.Parse(request.Body);
        var authorized = request.Headers.GetValueOrDefault("authorization") == Token
            || QueryHelpers.ParseQuery(request.Query).TryGetValue("apikey", out var key) && key == Key
            || body?["apikey"]?.GetValue<string>() == Key;
        if (!authorized)
        {
            await FakeOpenAiRoutes.FileAsync(context, 401, "openai/llm-v1-chat/responses/unauthorized.json");
            return;
        }

        if (body is null || (body.TryGetPropertyValue("messages", out var messages) && messages is null))
        {
            await FakeOpenAiRoutes.FileAsync(context, 400, "openai/llm-v1-chat/responses/bad_request.json");
            return;
        }

        context.Response.ContentType = "text/event-stream";
        var stream = new StringBuilder();
        foreach (var streamEvent in _events)
        {
            stream.Append(streamEvent).Append("\n\n");
        }

        await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(stream.ToString()), context.RequestAborted);
    }
}

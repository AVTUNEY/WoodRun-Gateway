using System.Text;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeOpenAiStreams
{
    private const string Id = "\"created\": 1712538905,    \"id\": \"chatcmpl-9BXtBvU8Tsw1U7CarzV71vQEjvYwq\",    \"model\": \"gpt-4-0613\",    \"object\": \"chat.completion.chunk\",    \"system_fingerprint\": null}";

    private static readonly string[] _good =
    [
        Event("\"content\": \"\",                \"role\": \"assistant\"", "null"),
        Event("\"content\": \"The \"", "null") + "\n\n" + Event("\"content\": \"answer \"", "null"),
        Event("\"content\": \"to 1 + \"", "null"),
        Event("\"content\": \"1 is \"", "null") + "\n\n" + Event("\"content\": \"2.\"", "null"),
        Event("", "\"stop\""),
        "data: [DONE]",
    ];

    public static async Task ReplyAsync(HttpContext context, RecordedRequest request)
    {
        if (!FakeOpenAiRoutes.IsAuthorized(request))
        {
            await FakeOpenAiRoutes.FileAsync(context, 401, "openai/llm-v1-chat/responses/unauthorized.json");
            return;
        }

        if (FakeOpenAiRoutes.Parse(request.Body) is not { } body || (body.TryGetPropertyValue("messages", out var messages) && messages is null))
        {
            await FakeOpenAiRoutes.FileAsync(context, 400, "openai/llm-v1-chat/responses/bad_request.json");
            return;
        }

        if (request.Path.EndsWith("/bad", StringComparison.Ordinal))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("{\"error\": { \"message\": \"failure of some kind\" }}\n", context.RequestAborted);
            return;
        }

        context.Response.ContentType = "text/event-stream";
        var stream = request.Path.EndsWith("/partial", StringComparison.Ordinal) ? Partial() : Good();
        await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(stream), context.RequestAborted);
    }

    private static string Good() => string.Concat(_good.Select(static item => item + "\n\n"));

    private static string Partial()
    {
        var third = _good[2];
        var split = third.IndexOf("w1U7", StringComparison.Ordinal);
        return string.Concat(_good[0], "\n\n", _good[1], "\n\n", third[..split], third[split..], "\n\n", _good[3], "\n\n", _good[4], "\n\n", _good[5], "\n\n");
    }

    private static string Event(string delta, string finishReason) =>
        "data: {    \"choices\": [        {            \"delta\": {" + (delta.Length == 0 ? "" : "                " + delta + "            ") + "},            \"finish_reason\": " + finishReason + ",            \"index\": 0,            \"logprobs\": null        }    ],    " + Id;
}

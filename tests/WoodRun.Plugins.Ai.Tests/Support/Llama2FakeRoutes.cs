using System.Text;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class Llama2FakeRoutes
{
    private const string Responses = "llama2/raw/responses/";

    private static readonly string[] _ollamaStream =
    [
        """{"model":"llama2","created_at":"2024-01-15T08:13:38Z","message":{"role":"assistant","content":"The answer "},"done":false}""",
        """{"model":"llama2","created_at":"2024-01-15T08:13:39Z","message":{"role":"assistant","content":"is 2."},"done":false}""",
        """{"model":"llama2","created_at":"2024-01-15T08:13:40Z","message":{"role":"assistant","content":""},"done":true,"prompt_eval_count":10,"eval_count":3}""",
    ];

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/raw/llm/v1/chat" or "/raw/llm/v1/completions" => RawAsync(context, request),
        "/ollama/api/chat" => OllamaStreamAsync(context, request),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task RawAsync(HttpContext context, RecordedRequest request)
    {
        if (request.Headers.GetValueOrDefault("authorization") != "Bearer llama2-key")
        {
            return FakeOpenAiRoutes.FileAsync(context, 401, Responses + "unauthorized.json");
        }

        var inputs = FakeOpenAiRoutes.Parse(request.Body)?["inputs"];
        var valid = inputs is System.Text.Json.Nodes.JsonValue value && value.TryGetValue<string>(out var text) && text.Contains("INST", StringComparison.Ordinal);
        return FakeOpenAiRoutes.FileAsync(context, valid ? 200 : 400, Responses + (valid ? "good.json" : "bad_request.json"));
    }

    private static async Task OllamaStreamAsync(HttpContext context, RecordedRequest request)
    {
        if (request.Headers.GetValueOrDefault("authorization") != "Bearer llama2-key")
        {
            await FakeOpenAiRoutes.FileAsync(context, 401, Responses + "unauthorized.json");
            return;
        }

        context.Response.ContentType = "application/x-ndjson";
        foreach (var line in _ollamaStream)
        {
            await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }
    }
}

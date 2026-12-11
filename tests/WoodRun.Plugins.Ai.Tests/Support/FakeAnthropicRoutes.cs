using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using WoodRun.Llm.Requests;

namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class FakeAnthropicRoutes
{
    private const string Chat = "anthropic/llm-v1-chat/responses/";
    private const string Completions = "anthropic/llm-v1-completions/responses/";
    private const string Key = "anthropic-key";

    private static readonly string[] _events =
    [
        "message_start", "content_block_start", "ping", "content_block_delta", "content_block_delta", "content_block_delta",
        "content_block_delta", "content_block_delta", "content_block_stop", "message_delta", "message_stop",
    ];

    private static readonly string[] _data =
    [
        """{"type":"message_start","message":{"id":"msg_013NVLwA2ypoPDJAxqC3G7wg","type":"message","role":"assistant","model":"claude-2.1","stop_sequence":null,"usage":{"input_tokens":15,"output_tokens":1},"content":[],"stop_reason":null}          }""",
        """{"type":"content_block_start","index":0,"content_block":{"type":"text","text":""}    }""",
        """{"type": "ping"}""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":"1"}       }""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" +"}               }""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" 1"}               }""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" ="}               }""",
        """{"type":"content_block_delta","index":0,"delta":{"type":"text_delta","text":" 2"}               }""",
        """{"type":"content_block_stop","index":0           }""",
        """{"type":"message_delta","delta":{"stop_reason":"end_turn","stop_sequence":null},"usage":{"output_tokens":9}}""",
        """{"type":"message_stop"}""",
    ];

    public static Task ReplyAsync(HttpContext context, RecordedRequest request) => request.Path switch
    {
        "/llm/v1/chat/good" => AuthorizedAsync(context, request, "messages", Chat, "good.json"),
        "/llm/v1/chat/bad_upstream_response" => AuthorizedAsync(context, request, "messages", Chat, "bad_upstream_response.json"),
        "/llm/v1/chat/no_usage_upstream_response" => AuthorizedAsync(context, request, "messages", Chat, "no_usage_response.json"),
        "/llm/v1/chat/malformed_usage_upstream_response" => AuthorizedAsync(context, request, "messages", Chat, "malformed_usage_response.json"),
        "/llm/v1/chat/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Chat + "bad_request.json"),
        "/llm/v1/chat/internal_server_error" => HtmlErrorAsync(context),
        "/llm/v1/chat/tool_choice" => ToolChoiceAsync(context, request),
        "/llm/v1/completions/good" => AuthorizedAsync(context, request, "prompt", Completions, "good.json"),
        "/llm/v1/completions/bad_request" => FakeOpenAiRoutes.FileAsync(context, 400, Completions + "bad_request.json"),
        "/anthropic/llm/v1/chat/good" => StreamAsync(context, request),
        _ => FakeOpenAiRoutes.FileAsync(context, 404, null),
    };

    private static Task AuthorizedAsync(HttpContext context, RecordedRequest request, string requiredField, string folder, string good)
    {
        if (request.Headers.GetValueOrDefault("x-api-key") != Key)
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

    private static Task ToolChoiceAsync(HttpContext context, RecordedRequest request)
    {
        var toolChoice = FakeOpenAiRoutes.Parse(request.Body)?["tool_choice"];
        context.Response.Headers["tool-choice"] = toolChoice?.ToJsonString() ?? "null";
        return FakeOpenAiRoutes.FileAsync(context, 200, Chat + "good.json");
    }

    private static async Task StreamAsync(HttpContext context, RecordedRequest request)
    {
        var body = FakeOpenAiRoutes.Parse(request.Body);
        var authorized = request.Headers.GetValueOrDefault("api-key") == Key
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
        for (var index = 0; index < _events.Length; index++)
        {
            stream.Append("event: ").Append(_events[index]).Append('\n').Append("data: ").Append(_data[index]).Append("\n\n");
        }

        await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes(stream.ToString()), context.RequestAborted);
    }

    internal static JsonNode? ToolChoice(HttpResponseMessage response) =>
        response.Headers.TryGetValues("tool-choice", out var values) ? JsonNode.Parse(values.First()) : null;
}

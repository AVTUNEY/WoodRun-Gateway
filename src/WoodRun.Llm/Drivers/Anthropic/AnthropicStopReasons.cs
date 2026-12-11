using System.Text.Json.Nodes;

namespace WoodRun.Llm.Drivers.Anthropic;

internal static class AnthropicStopReasons
{
    private const string DefaultReason = "end_turn";

    public static void SetFinishReason(JsonObject choice, JsonObject response)
    {
        var reason = response["stop_reason"] is JsonValue value && value.TryGetValue<string>(out var text) ? text : DefaultReason;
        if (Map(reason) is { } mapped)
        {
            choice["finish_reason"] = mapped;
        }
    }

    private static string? Map(string reason) => reason switch
    {
        "max_tokens" => "length",
        "end_turn" => "stop",
        "tool_use" => "tool_calls",
        "guardrail_intervened" => "guardrail_intervened",
        _ => null,
    };
}

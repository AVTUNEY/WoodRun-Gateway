using System.Collections.Frozen;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockStopReasons
{
    private const string DefaultReason = "stop";

    private static readonly FrozenDictionary<string, string> _reasons = new Dictionary<string, string>
    {
        ["max_tokens"] = "length",
        ["end_turn"] = "stop",
        ["tool_use"] = "tool_calls",
        ["guardrail_intervened"] = "guardrail_intervened",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    public static string ToOpenAi(JsonNode? stopReason) =>
        LuaJson.AsString(stopReason) is { } reason && _reasons.TryGetValue(reason, out var mapped) ? mapped : DefaultReason;
}

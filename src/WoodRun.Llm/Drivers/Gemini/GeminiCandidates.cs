using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiCandidates
{
    private const string SafetyReason = "SAFETY";

    public static JsonNode? First(JsonNode? response) =>
        LuaTables.Get(response, "candidates") is JsonArray { Count: > 0 } candidates ? candidates[0] : null;

    public static bool IsSafetyFailure(JsonNode? response) => LuaJson.AsString(LuaTables.Get(First(response), "finishReason")) == SafetyReason;

    public static bool IsResponseContent(JsonNode? response) => LuaTables.IsTruthy(FirstPart(response), "text");

    public static bool IsToolContent(JsonNode? response) => LuaTables.IsTruthy(FirstPart(response), "functionCall");

    public static JsonArray Parts(JsonNode? response) => (JsonArray)LuaTables.Get(LuaTables.Get(First(response), "content"), "parts")!;

    public static JsonArray ToolCalls(JsonNode? response, bool withType)
    {
        var calls = new JsonArray();
        foreach (var part in Parts(response))
        {
            var functionCall = LuaTables.Get(part, "functionCall");
            var function = new JsonObject();
            LuaTables.Copy(function, "name", functionCall, "name");
            function["arguments"] = CjsonText.Encode(LuaTables.Get(functionCall, "args"));
            var call = new JsonObject { ["function"] = function };
            if (withType)
            {
                call["type"] = "function";
            }

            calls.Add((JsonNode)call);
        }

        return calls;
    }

    private static JsonNode? FirstPart(JsonNode? response) =>
        LuaTables.Get(LuaTables.Get(First(response), "content"), "parts") is JsonArray { Count: > 0 } parts ? parts[0] : null;
}

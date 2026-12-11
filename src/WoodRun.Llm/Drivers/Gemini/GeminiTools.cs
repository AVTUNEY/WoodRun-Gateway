using System.Text.Json.Nodes;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiTools
{
    public static JsonArray? ToGemini(JsonNode? tools)
    {
        if (tools is not JsonArray list)
        {
            return null;
        }

        var declarations = new SortedDictionary<int, JsonNode?>();
        for (var index = 0; index < list.Count; index++)
        {
            if (LuaTables.IsTruthy(list[index], "function"))
            {
                declarations[index] = LuaTables.Get(list[index], "function")?.DeepClone();
            }
        }

        if (declarations.Count == 0)
        {
            return null;
        }

        return new JsonArray(new JsonObject { ["function_declarations"] = LuaTables.Sparse(declarations) });
    }
}

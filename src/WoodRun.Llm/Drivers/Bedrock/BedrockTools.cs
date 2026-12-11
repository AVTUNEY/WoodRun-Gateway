using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static class BedrockTools
{
    public static JsonArray? ToBedrock(JsonNode? tools)
    {
        if (tools is not JsonArray list)
        {
            return null;
        }

        var converted = new SortedDictionary<int, JsonNode?>();
        for (var index = 0; index < list.Count; index++)
        {
            if (LuaTables.IsTruthy(list[index], "function"))
            {
                converted[index] = new JsonObject { ["toolSpec"] = ToolSpec(LuaTables.Get(list[index], "function")) };
            }
        }

        return converted.Count == 0 ? null : LuaTables.Sparse(converted);
    }

    public static JsonArray? FromBedrock(JsonArray? content)
    {
        if (content is null)
        {
            return null;
        }

        JsonArray? used = null;
        foreach (var part in content)
        {
            if (!LuaTables.IsTruthy(part, "toolUse"))
            {
                continue;
            }

            used ??= [];
            used.Add((JsonNode)ToolCall(LuaTables.Get(part, "toolUse")));
        }

        return used;
    }

    private static JsonObject ToolSpec(JsonNode? function)
    {
        var spec = new JsonObject();
        LuaTables.Copy(spec, "name", function, "name");
        LuaTables.Copy(spec, "description", function, "description");
        var inputSchema = new JsonObject();
        LuaTables.Copy(inputSchema, "json", function, "parameters");
        spec["inputSchema"] = inputSchema;
        return spec;
    }

    private static JsonObject ToolCall(JsonNode? toolUse)
    {
        var function = new JsonObject();
        var input = LuaTables.Get(toolUse, "input");
        if (LuaTables.IsNonEmptyTable(input))
        {
            function["arguments"] = CjsonText.Encode(input);
        }

        LuaTables.Copy(function, "name", toolUse, "name");
        var call = new JsonObject { ["function"] = function };
        LuaTables.Copy(call, "id", toolUse, "toolUseId");
        call["type"] = "function";
        return call;
    }
}

using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Adapters.Gemini;

internal static class GeminiNativeParts
{
    public static JsonObject? ToOpenAi(JsonNode? part)
    {
        if (LuaTables.IsTruthy(part, "text"))
        {
            return new JsonObject { ["type"] = "text", ["text"] = LuaTables.Get(part, "text")?.DeepClone() };
        }

        if (LuaTables.IsTruthy(part, "inline_data"))
        {
            var inline = LuaTables.Get(part, "inline_data");
            var url = string.Concat("data:", LuaText(LuaTables.Get(inline, "mime_type")), ";base64,", LuaText(LuaTables.Get(inline, "data")));
            return ImageUrl(url);
        }

        if (LuaTables.IsTruthy(part, "file_data"))
        {
            return ImageUrl(LuaTables.Get(LuaTables.Get(part, "file_data"), "file_uri")?.DeepClone());
        }

        if (LuaTables.IsTruthy(part, "functionCall"))
        {
            var call = LuaTables.Get(part, "functionCall");
            var function = new JsonObject();
            LuaTables.Copy(function, "name", call, "name");
            LuaTables.Copy(function, "id", call, "name");
            function["arguments"] = CjsonText.Encode(LuaTables.Get(call, "args"));
            return new JsonObject { ["type"] = "function", ["function"] = function };
        }

        return null;
    }

    private static JsonObject ImageUrl(JsonNode? url)
    {
        var image = new JsonObject();
        if (url is not null)
        {
            image["url"] = url;
        }

        return new JsonObject { ["type"] = "image_url", ["image_url"] = image };
    }

    private static string LuaText(JsonNode? value) => value is null ? "nil" : LuaJson.AsString(value) ?? value.ToJsonString();
}

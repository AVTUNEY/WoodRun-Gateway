using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Drivers.Gemini;

internal static class GeminiParts
{
    public const string UncaughtLuaError = "nil";

    private const int MinimumImageUrlBytes = 10;
    private const int ProtocolProbeLength = 6;
    private const string DataProtocol = "data";
    private const string GenericImageType = "image/generic";
    private const string MissingImageUrl = "message part type is 'image_url' but is missing .image_url.url block";
    private const string MissingText = "message part type is 'text' but is missing .text block";
    private const string ShortImageUrl = "could not decode OpenAI image-part, image URL is less than 10 bytes, which is not parsable";

    public static LlmResult<JsonObject?> ToGemini(JsonNode? part)
    {
        if (part is null)
        {
            return LlmResults.Ok<JsonObject?>(null);
        }

        return LuaJson.AsString(LuaTables.Get(part, "type")) switch
        {
            "image_url" => Image(LuaTables.Get(part, "image_url")),
            "text" when LuaTables.IsTruthy(part, "text") => LlmResults.Ok<JsonObject?>(new JsonObject { ["text"] = part["text"]?.DeepClone() }),
            "text" => LlmResults.Fail<JsonObject?>(MissingText),
            { } type => LlmResults.Fail<JsonObject?>(string.Concat("cannot transform part of type '", type, "' to Gemini format")),
            null => LlmResults.Fail<JsonObject?>(UncaughtLuaError),
        };
    }

    private static LlmResult<JsonObject?> Image(JsonNode? imageUrl)
    {
        if (!LuaTables.IsTruthy(imageUrl, "url"))
        {
            return LlmResults.Fail<JsonObject?>(MissingImageUrl);
        }

        if (LuaJson.AsString(LuaTables.Get(imageUrl, "url")) is not { } url)
        {
            return LlmResults.Fail<JsonObject?>(UncaughtLuaError);
        }

        if (Encoding.UTF8.GetByteCount(url) < MinimumImageUrlBytes)
        {
            return LlmResults.Fail<JsonObject?>(ShortImageUrl);
        }

        var probe = url[..Math.Min(ProtocolProbeLength, url.Length)];
        var protocol = probe.Split(':')[0];
        if (protocol != DataProtocol)
        {
            return LlmResults.Ok<JsonObject?>(new JsonObject { ["fileData"] = new JsonObject { ["fileUri"] = url, ["mimeType"] = GenericImageType } });
        }

        return InlineData(url[(protocol.Length + 1)..]);
    }

    private static LlmResult<JsonObject?> InlineData(string coordinates)
    {
        var outer = coordinates.Split(';');
        if (outer.Length < 2)
        {
            return LlmResults.Fail<JsonObject?>(UncaughtLuaError);
        }

        var inner = outer[1].Split(',');
        var inline = new JsonObject();
        if (inner.Length > 1)
        {
            inline["data"] = inner[1];
        }

        inline["mimeType"] = outer[0];
        return LlmResults.Ok<JsonObject?>(new JsonObject { ["inlineData"] = inline });
    }
}

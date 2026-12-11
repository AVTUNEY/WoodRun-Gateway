using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Llm.Client;

public static class LlmJsonInstructions
{
    private const int DefaultStatus = 200;
    private const string NotTable = "input not table or string";

    public static LlmResult<LlmResponseInstructions> Parse(string body)
    {
        ArgumentNullException.ThrowIfNull(body);
        var decoded = CjsonText.DecodeByteStrings(Encoding.UTF8.GetBytes(body));
        return decoded.Error is { } decodeError
            ? LlmResults.Fail<LlmResponseInstructions>(decodeError)
            : Parse(LlmByteStrings.ToUtf8(decoded.Value));
    }

    public static LlmResult<LlmResponseInstructions> Parse(JsonNode? body)
    {
        if (body is not (JsonObject or JsonArray))
        {
            return LlmResults.Fail<LlmResponseInstructions>(NotTable);
        }

        var table = body as JsonObject;
        return LlmResults.Ok(new LlmResponseInstructions(
            table?["headers"],
            table?["body"] ?? body,
            table?["status"] ?? JsonValue.Create(DefaultStatus)));
    }
}

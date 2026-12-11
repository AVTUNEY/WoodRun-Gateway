using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Lua;

public static class CjsonText
{
    public static string Encode(JsonNode? node, bool escapeForwardSlash = true, bool emptyArrayAsObject = true)
    {
        var output = new StringBuilder();
        new CjsonWriter(output, escapeForwardSlash, emptyArrayAsObject).Write(node);
        return output.ToString();
    }

    public static string Encode(JsonNode? node, bool escapeForwardSlash, Func<JsonArray, bool> isArrayTable)
    {
        var output = new StringBuilder();
        new CjsonWriter(output, escapeForwardSlash, emptyArrayAsObject: true, isArrayTable).Write(node);
        return output.ToString();
    }

    public static CjsonDecodeResult DecodeByteStrings(ReadOnlySpan<byte> json) => new CjsonReader(json).Read();
}

using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Pdk.Logging;

public static class LogEntryText
{
    private const string TriesField = "tries";

    public static string Encode(JsonObject entry) => CjsonText.Encode(entry, escapeForwardSlash: false, static array => IsTries(array));

    private static bool IsTries(JsonArray array) => array.Parent is JsonObject { Parent: null } && array.GetPropertyName() == TriesField;
}

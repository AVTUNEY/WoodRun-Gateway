using System.Text.Json.Nodes;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class VaultReferences
{
    private const string Prefix = "{vault://";
    private const string Suffix = "}";

    public static bool IsReference(string value) =>
        value.StartsWith(Prefix, StringComparison.Ordinal) && value.EndsWith(Suffix, StringComparison.Ordinal);

    public static bool IsReference(JsonNode? value) => LuaValues.TryGetString(value, out var text) && IsReference(text);
}

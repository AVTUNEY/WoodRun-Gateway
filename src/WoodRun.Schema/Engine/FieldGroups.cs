using System.Text.Json.Nodes;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Engine;

internal static class FieldGroups
{
    public static string? MutuallyRequired(JsonNode? entity, IReadOnlyList<string> names)
    {
        var nonEmpty = names.Count(name => LuaValues.IsNonEmpty(FieldPath.Get(entity, name)));
        return nonEmpty == 0 || nonEmpty == names.Count ? null : LuaFormat.QuotedList(names);
    }
}

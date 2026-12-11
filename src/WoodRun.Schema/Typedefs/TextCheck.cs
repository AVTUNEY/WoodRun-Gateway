using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Lua;

namespace WoodRun.Schema.Typedefs;

internal static class TextCheck
{
    public static Func<JsonNode, CheckResult> From(Func<string, string?> findError) =>
        value =>
        {
            if (!LuaValues.TryGetString(value, out var text))
            {
                return CheckResult.Ok;
            }

            var error = findError(text);
            return error is null ? CheckResult.Ok : CheckResult.Fail(error);
        };
}

using System.Globalization;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2Nodes
{
    public static JsonNode? Text(string? value) => value is null ? null : JsonValue.Create(value);

    public static string NumberText(JsonValue value) =>
        LuaNumberText.Format(double.Parse(value.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture));
}

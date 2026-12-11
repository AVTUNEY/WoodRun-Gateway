using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionShorthands
{
    private const string Off = "off";
    private const string Lax = "Lax";

    public static IReadOnlyList<ShorthandField> All { get; } =
    [
        Renamed("cookie_lifetime", FieldType.Number, "rolling_timeout"),
        Shorthand("cookie_idletime", FieldType.Number, static value => new JsonObject { ["idling_timeout"] = value is null ? 0 : value.DeepClone() }),
        Shorthand("cookie_renew", FieldType.Number, static _ => null),
        Renamed("cookie_discard", FieldType.Number, "stale_ttl"),
        Shorthand("cookie_samesite", FieldType.String, static value => new JsonObject { ["cookie_same_site"] = IsOff(value) ? Lax : value?.DeepClone() }),
        Renamed("cookie_httponly", FieldType.Boolean, "cookie_http_only"),
        Renamed("cookie_persistent", FieldType.Boolean, "remember"),
    ];

    private static ShorthandField Renamed(string name, FieldType type, string target) =>
        Shorthand(name, type, value => new JsonObject { [target] = value?.DeepClone() });

    private static ShorthandField Shorthand(string name, FieldType type, Func<JsonNode?, JsonObject?> expand) => new()
    {
        Field = new FieldDefinition { Name = name, Type = type },
        Expand = expand,
    };

    private static bool IsOff(JsonNode? value) =>
        value is JsonValue text && text.GetValueKind() == JsonValueKind.String && text.GetValue<string>() == Off;
}

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2QueryText
{
    private const string LowerHex = "0123456789abcdef";

    public static JsonObject Decode(string? query) => LuaArgs.ToJson(QueryArgs.Parse(query ?? ""));

    public static string Encode(JsonObject arguments)
    {
        var parts = new List<string>();
        foreach (var name in arguments.Select(static pair => pair.Key).Order(StringComparer.Ordinal))
        {
            var value = arguments[name];
            if (value is JsonArray items)
            {
                for (var index = 0; index < items.Count; index++)
                {
                    parts.Add(Escape($"{name}[{index + 1}]") + "=" + Escape(Text(items[index])));
                }

                continue;
            }

            if (value is null)
            {
                parts.Add(Escape(name) + "=");
                continue;
            }

            var text = Text(value);
            parts.Add(text.Length == 0 ? Escape(name) : Escape(name) + "=" + Escape(text));
        }

        return string.Join('&', parts);
    }

    public static string Escape(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var value in Encoding.UTF8.GetBytes(text))
        {
            if (char.IsAsciiLetterOrDigit((char)value) || value == '_')
            {
                builder.Append((char)value);
                continue;
            }

            builder.Append('%').Append(LowerHex[value >> 4]).Append(LowerHex[value & 0xF]);
        }

        return builder.ToString();
    }

    private static string Text(JsonNode? value) => value switch
    {
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String => scalar.GetValue<string>(),
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.Number => OAuth2Nodes.NumberText(scalar),
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.True => "true",
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.False => "false",
        _ => "",
    };
}

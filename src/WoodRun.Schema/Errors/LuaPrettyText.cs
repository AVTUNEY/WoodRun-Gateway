using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace WoodRun.Schema.Errors;

public static partial class LuaPrettyText
{
    private static readonly HashSet<string> _keywords =
    [
        "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local", "nil",
        "not", "or", "repeat", "return", "then", "true", "until", "while",
    ];

    public static string Write(JsonObject table)
    {
        var builder = new StringBuilder("{");
        var first = true;
        foreach (var (key, value) in table.OrderBy(static pair => pair.Key, StringComparer.Ordinal))
        {
            if (!first)
            {
                builder.Append(',');
            }

            first = false;
            builder.Append(KeyText(key)).Append('=').Append(ValueText(value));
        }

        return builder.Append('}').ToString();
    }

    public static string Quote(string text)
    {
        var builder = new StringBuilder("\"");
        foreach (var character in text)
        {
            builder.Append(character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\n' => "\\n",
                '\r' => "\\r",
                '\0' => "\\0",
                _ when char.IsControl(character) => "\\" + ((int)character).ToString(CultureInfo.InvariantCulture),
                _ => character.ToString(),
            });
        }

        return builder.Append('"').ToString();
    }

    private static string KeyText(string key) =>
        Identifier().IsMatch(key) && !_keywords.Contains(key) ? key : "[" + Quote(key) + "]";

    private static string ValueText(JsonNode? value) => value switch
    {
        null => "\"userdata: NULL\"",
        JsonObject nested => Write(nested),
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.String => Quote(scalar.GetValue<string>()),
        _ => value.ToJsonString(),
    };

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex Identifier();
}

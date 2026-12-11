using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using WoodRun.Core.Lua;
using WoodRun.Llm;

namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal static partial class AiPromptTemplateRenderer
{
    private const string NotAnObject = "properties must be an object";
    private const string NotAString = "property values must be a string, got ";
    private const string Missing = "missing template parameters: ";
    private const int Braces = 2;

    public static LlmResult<string> Render(AiPromptTemplateEntry template, JsonNode? properties)
    {
        ArgumentNullException.ThrowIfNull(template);
        var sanitized = Sanitize(properties);
        if (!sanitized.IsSuccess)
        {
            return LlmResults.Fail<string>(sanitized.Error!);
        }

        var result = Substitute(template.Template, sanitized.Value!);
        var missing = new List<string>();
        foreach (var match in Placeholder().EnumerateMatches(result))
        {
            var name = string.Concat("[", NameOf(result, match), "]");
            if (!missing.Contains(name))
            {
                missing.Add(name);
            }
        }

        return missing.Count > 0 ? LlmResults.Fail<string>(Missing + string.Join(", ", missing)) : LlmResults.Ok(result);
    }

    private static string Substitute(string template, Dictionary<string, string> values)
    {
        var output = new StringBuilder(template.Length);
        var copied = 0;
        foreach (var match in Placeholder().EnumerateMatches(template))
        {
            output.Append(template, copied, match.Index - copied);
            var name = NameOf(template, match).ToString();
            if (values.TryGetValue(name, out var value))
            {
                output.Append(value);
            }
            else
            {
                output.Append(template, match.Index, match.Length);
            }

            copied = match.Index + match.Length;
        }

        return output.Append(template, copied, template.Length - copied).ToString();
    }

    private static ReadOnlySpan<char> NameOf(string text, ValueMatch match) =>
        text.AsSpan(match.Index + Braces, match.Length - (2 * Braces));

    private static LlmResult<Dictionary<string, string>> Sanitize(JsonNode? properties)
    {
        if (properties is JsonArray { Count: 0 })
        {
            return LlmResults.Ok(new Dictionary<string, string>(StringComparer.Ordinal));
        }

        if (properties is not JsonObject table)
        {
            return LlmResults.Fail<Dictionary<string, string>>(NotAnObject);
        }

        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in table)
        {
            if (value is not JsonValue scalar || scalar.GetValueKind() != JsonValueKind.String)
            {
                return LlmResults.Fail<Dictionary<string, string>>(NotAString + LuaTypeName(value));
            }

            var encoded = CjsonText.Encode(scalar);
            result[key] = encoded[1..^1];
        }

        return LlmResults.Ok(result);
    }

    private static string LuaTypeName(JsonNode? value) => value switch
    {
        null => "userdata",
        JsonObject or JsonArray => "table",
        JsonValue scalar when scalar.GetValueKind() == JsonValueKind.Number => "number",
        _ => "boolean",
    };

    [GeneratedRegex("{{([A-Za-z0-9_]+)}}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}

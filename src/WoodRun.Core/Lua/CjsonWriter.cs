using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Lua;

internal sealed class CjsonWriter(StringBuilder output, bool escapeForwardSlash, bool emptyArrayAsObject, Func<JsonArray, bool>? isArrayTable = null)
{
    private const char FirstPrintable = ' ';
    private const char Delete = '\u007f';

    public void Write(JsonNode? node)
    {
        switch (node)
        {
            case null:
                output.Append("null");
                break;
            case JsonObject table:
                WriteObject(table);
                break;
            case JsonArray { Count: 0 } empty when emptyArrayAsObject && isArrayTable?.Invoke(empty) != true:
                output.Append("{}");
                break;
            case JsonArray array:
                WriteArray(array);
                break;
            case JsonValue value:
                WriteValue(value);
                break;
        }
    }

    private void WriteObject(JsonObject table)
    {
        output.Append('{');
        var first = true;
        foreach (var (key, value) in table)
        {
            output.Append(first ? "" : ",");
            first = false;
            WriteString(key);
            output.Append(':');
            Write(value);
        }

        output.Append('}');
    }

    private void WriteArray(JsonArray array)
    {
        output.Append('[');
        for (var index = 0; index < array.Count; index++)
        {
            output.Append(index == 0 ? "" : ",");
            Write(array[index]);
        }

        output.Append(']');
    }

    private void WriteValue(JsonValue value)
    {
        switch (value.GetValueKind())
        {
            case JsonValueKind.String:
                WriteString(value.GetValue<string>());
                break;
            case JsonValueKind.Number:
                output.Append(LuaNumberText.Format(NumberOf(value)));
                break;
            default:
                output.Append(value.ToJsonString());
                break;
        }
    }

    private static double NumberOf(JsonValue value) => value switch
    {
        _ when value.TryGetValue<double>(out var number) => number,
        _ when value.TryGetValue<long>(out var integer) => integer,
        _ when value.TryGetValue<int>(out var small) => small,
        _ => double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture),
    };

    private void WriteString(string text)
    {
        output.Append('"');
        foreach (var character in text)
        {
            var escaped = character switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '/' when escapeForwardSlash => "\\/",
                '\b' => "\\b",
                '\f' => "\\f",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                _ => null,
            };
            if (escaped is not null)
            {
                output.Append(escaped);
            }
            else if (character is < FirstPrintable or Delete)
            {
                output.Append(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}");
            }
            else
            {
                output.Append(character);
            }
        }

        output.Append('"');
    }
}

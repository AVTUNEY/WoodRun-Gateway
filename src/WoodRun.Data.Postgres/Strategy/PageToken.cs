using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Strategy;

internal static class PageToken
{
    public static string Encode(JsonObject row, TableLayout layout)
    {
        var values = new JsonArray();
        foreach (var column in layout.PrimaryKey)
        {
            values.Add(row[column.FieldName]?.DeepClone());
        }

        return Convert.ToBase64String(Encoding.UTF8.GetBytes(Core.Lua.CjsonText.Encode(values))).TrimEnd('=');
    }

    public static (JsonArray? Values, string? Error) Decode(string token)
    {
        var padded = token.PadRight(token.Length + ((4 - (token.Length % 4)) % 4), '=');
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(padded);
        }
        catch (FormatException)
        {
            return (null, "bad base64 encoding");
        }

        try
        {
            return JsonNode.Parse(bytes) is JsonArray values ? (values, null) : (null, "bad json encoding");
        }
        catch (System.Text.Json.JsonException)
        {
            return (null, "bad json encoding");
        }
    }
}

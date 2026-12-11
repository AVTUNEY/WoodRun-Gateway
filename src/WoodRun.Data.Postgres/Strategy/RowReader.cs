using System.Globalization;
using System.Text.Json.Nodes;
using Npgsql;

namespace WoodRun.Data.Postgres.Strategy;

internal static class RowReader
{
    public static JsonObject Read(NpgsqlDataReader reader, TableLayout layout)
    {
        var row = new JsonObject();
        for (var ordinal = 0; ordinal < reader.FieldCount; ordinal++)
        {
            var name = reader.GetName(ordinal);
            row[name] = reader.IsDBNull(ordinal) ? null : Value(reader.GetValue(ordinal), layout.KindOf(name));
        }

        return Expand(row, layout);
    }

    private static JsonObject Expand(JsonObject row, TableLayout layout)
    {
        foreach (var (entity, columns) in layout.Foreign)
        {
            var allPresent = columns.All(column => row[column.Name] is not null);
            var reference = allPresent ? new JsonObject() : null;
            foreach (var column in columns)
            {
                if (reference is not null && column.ForeignField != TableLayout.WorkspaceColumn)
                {
                    reference[column.ForeignField!] = row[column.Name]?.DeepClone();
                }

                row.Remove(column.Name);
            }

            row[entity] = reference;
        }

        return row;
    }

    private static JsonNode? Value(object value, ColumnKind? kind) => (value, kind) switch
    {
        (string json, ColumnKind.Json) => JsonNode.Parse(json),
        (string[] jsons, ColumnKind.JsonArray) => new JsonArray([.. jsons.Select(static json => JsonNode.Parse(json))]),
        _ => Value(value),
    };

    private static JsonNode? Value(object value) => value switch
    {
        string text => JsonValue.Create(text),
        Guid id => JsonValue.Create(id.ToString()),
        bool flag => JsonValue.Create(flag),
        short number => JsonValue.Create((long)number),
        int number => JsonValue.Create((long)number),
        long number => JsonValue.Create(number),
        decimal number => Number((double)number),
        double number => Number(number),
        float number => Number(number),
        string[] texts => new JsonArray([.. texts.Select(static text => (JsonNode?)JsonValue.Create(text))]),
        Guid[] ids => new JsonArray([.. ids.Select(static id => (JsonNode?)JsonValue.Create(id.ToString()))]),
        double[] numbers => new JsonArray([.. numbers.Select(static number => Number(number))]),
        DateTime time => Number(new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Utc)).ToUnixTimeMilliseconds() / 1000.0),
        _ => JsonNode.Parse(Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null"),
    };

    private static JsonValue Number(double number) =>
        number == Math.Floor(number) && Math.Abs(number) < 9007199254740992 ? JsonValue.Create((long)number) : JsonValue.Create(number);
}

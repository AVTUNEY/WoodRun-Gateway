using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;
using NpgsqlTypes;

namespace WoodRun.Data.Postgres.Strategy;

internal static class ParameterValues
{
    public static NpgsqlParameter Create(JsonNode? value, ColumnKind kind) => kind switch
    {
        ColumnKind.Text => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Text, Value = Text(value) },
        ColumnKind.Uuid => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Uuid, Value = Uuid(value) },
        ColumnKind.WholeNumber => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Bigint, Value = Number(value) is { } number ? (long)number : DBNull.Value },
        ColumnKind.Number => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Double, Value = Number(value) is { } number ? number : DBNull.Value },
        ColumnKind.Timestamp => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Double, Value = Number(value) is { } seconds ? Math.Round(seconds, 3) : DBNull.Value },
        ColumnKind.Boolean => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Boolean, Value = value is JsonValue flag && flag.GetValueKind() is JsonValueKind.True or JsonValueKind.False ? flag.GetValue<bool>() : DBNull.Value },
        ColumnKind.Json => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = value is null ? DBNull.Value : value.ToJsonString() },
        ColumnKind.TextArray => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Text, Value = Array(value, static item => item?.GetValue<string>()) },
        ColumnKind.UuidArray => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Uuid, Value = Array(value, static item => Guid.Parse(item!.GetValue<string>())) },
        ColumnKind.NumberArray => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Double, Value = Array(value, static item => Number(item) ?? 0) },
        _ => new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Array | NpgsqlDbType.Jsonb, Value = Array(value, static item => item?.ToJsonString()) },
    };

    public static double? Number(JsonNode? value) => value is JsonValue number && number.GetValueKind() == JsonValueKind.Number
        ? number.TryGetValue<double>(out var real) ? real
        : number.TryGetValue<long>(out var whole) ? whole
        : number.TryGetValue<int>(out var small) ? small
        : double.Parse(number.ToJsonString(), System.Globalization.CultureInfo.InvariantCulture)
        : null;

    private static object Text(JsonNode? value) => value is JsonValue text && text.GetValueKind() == JsonValueKind.String
        ? text.GetValue<string>()
        : value is null ? DBNull.Value : value.ToJsonString();

    private static object Uuid(JsonNode? value) =>
        value is JsonValue text && text.GetValueKind() == JsonValueKind.String && Guid.TryParse(text.GetValue<string>(), out var id) ? id : DBNull.Value;

    private static object Array<T>(JsonNode? value, Func<JsonNode?, T> convert) =>
        value is JsonArray items ? items.Select(convert).ToArray() : DBNull.Value;
}

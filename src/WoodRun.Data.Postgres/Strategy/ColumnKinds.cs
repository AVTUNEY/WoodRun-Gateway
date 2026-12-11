using WoodRun.Schema.Definitions;

namespace WoodRun.Data.Postgres.Strategy;

internal static class ColumnKinds
{
    public static ColumnKind For(FieldDefinition field) => field.Type switch
    {
        _ when field.Timestamp => ColumnKind.Timestamp,
        FieldType.String when field.Uuid => ColumnKind.Uuid,
        FieldType.Integer => ColumnKind.WholeNumber,
        FieldType.Number => ColumnKind.Number,
        FieldType.Boolean => ColumnKind.Boolean,
        FieldType.Array or FieldType.Set => ArrayKind(field.Elements),
        FieldType.Map or FieldType.Record or FieldType.Json => ColumnKind.Json,
        _ => ColumnKind.Text,
    };

    private static ColumnKind ArrayKind(FieldDefinition? elements) => elements switch
    {
        null => ColumnKind.TextArray,
        { Type: FieldType.Map or FieldType.Record or FieldType.Json } => ColumnKind.JsonArray,
        { Type: FieldType.String, Uuid: true } => ColumnKind.UuidArray,
        { Type: FieldType.Integer or FieldType.Number } => ColumnKind.NumberArray,
        _ => ColumnKind.TextArray,
    };
}

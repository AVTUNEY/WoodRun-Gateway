namespace WoodRun.Data.Postgres.Strategy;

public enum ColumnKind
{
    Text,
    Uuid,
    WholeNumber,
    Number,
    Boolean,
    Timestamp,
    Json,
    TextArray,
    UuidArray,
    JsonArray,
    NumberArray,
}

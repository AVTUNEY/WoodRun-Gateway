namespace WoodRun.Data.Postgres.Strategy;

internal static class SqlText
{
    public static string Identifier(string name) => string.Concat("\"", name.Replace("\"", "\"\"", StringComparison.Ordinal), "\"");

    public static string Placeholder(int index, ColumnKind kind) => kind == ColumnKind.Timestamp
        ? string.Concat("TO_TIMESTAMP($", index.ToString(System.Globalization.CultureInfo.InvariantCulture), "::double precision) AT TIME ZONE 'UTC'")
        : string.Concat("$", index.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

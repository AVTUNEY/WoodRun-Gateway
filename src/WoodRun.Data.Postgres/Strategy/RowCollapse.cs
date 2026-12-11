using System.Text.Json.Nodes;

namespace WoodRun.Data.Postgres.Strategy;

internal static class RowCollapse
{
    public static JsonObject Apply(TableLayout layout, params JsonObject?[] sources)
    {
        var row = new JsonObject();
        foreach (var source in sources)
        {
            foreach (var (key, value) in source ?? [])
            {
                row[key] = value?.DeepClone();
            }
        }

        foreach (var (entity, columns) in layout.Foreign)
        {
            if (!row.TryGetPropertyValue(entity, out var reference))
            {
                continue;
            }

            foreach (var column in columns)
            {
                row[column.Name] = (reference as JsonObject)?[column.ForeignField!]?.DeepClone();
            }

            row.Remove(entity);
        }

        return row;
    }
}

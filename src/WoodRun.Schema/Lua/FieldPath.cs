using System.Text.Json.Nodes;
using WoodRun.Schema.Definitions;
using WoodRun.Schema.Errors;

namespace WoodRun.Schema.Lua;

internal static class FieldPath
{
    private const char Separator = '.';

    public static FieldValue Get(JsonNode? table, string path)
    {
        if (table is null)
        {
            return FieldValue.Absent;
        }

        var dot = path.IndexOf(Separator, StringComparison.Ordinal);
        if (dot < 0)
        {
            return JsonTree.Get(table, path);
        }

        return Get(JsonTree.Get(table, path[..dot]).Node, path[(dot + 1)..]);
    }

    public static FieldValue Walk(JsonObject table, IReadOnlyList<string> path)
    {
        JsonNode? current = table;
        foreach (var element in path)
        {
            var next = JsonTree.Get(current, element);
            if (!next.IsPresent)
            {
                return FieldValue.Absent;
            }

            current = next.Node;
        }

        return FieldValue.Of(current);
    }

    public static void Set(JsonObject table, string path, FieldValue value)
    {
        var dot = path.IndexOf(Separator, StringComparison.Ordinal);
        if (dot < 0)
        {
            JsonTree.Put(table, path, value);
            return;
        }

        var head = path[..dot];
        var existing = JsonTree.Get(table, head);
        if (!existing.IsPresent)
        {
            table[head] = new JsonObject();
        }

        if (table[head] is JsonObject nested)
        {
            Set(nested, path[(dot + 1)..], value);
        }
    }

    public static void SetError(ErrorTree errors, string path, ErrorValue error)
    {
        var dot = path.IndexOf(Separator, StringComparison.Ordinal);
        if (dot < 0)
        {
            errors.Set(path, error);
            return;
        }

        var head = path[..dot];
        if (errors[head] is null)
        {
            errors.Set(head, new ErrorTree());
        }

        if (errors[head] is ErrorTree nested)
        {
            SetError(nested, path[(dot + 1)..], error);
        }
    }

    public static FieldDefinition? FindField(Func<string, FieldDefinition?> topLevel, string path)
    {
        var dot = path.IndexOf(Separator, StringComparison.Ordinal);
        if (dot < 0)
        {
            return topLevel(path);
        }

        var record = topLevel(path[..dot]);
        return record is null ? null : FindField(name => FindNested(record, name), path[(dot + 1)..]);
    }

    private static FieldDefinition? FindNested(FieldDefinition record, string name) =>
        record.Fields?.LastOrDefault(field => field.Name == name);
}

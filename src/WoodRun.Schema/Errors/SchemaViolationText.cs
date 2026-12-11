using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Schema.Errors;

public static class SchemaViolationText
{
    public static string Format(ErrorTree errors)
    {
        var parts = new List<string>(errors.EntityErrors);
        foreach (var (key, value) in Sorted(errors.Entries).Where(static entry => entry.Key.Name != ErrorTree.EntityKey))
        {
            if (value is ErrorTree nested)
            {
                parts.AddRange(Sorted(nested.Entries).Select(entry => $"{key}.{entry.Key}: {ValueText(entry.Value)}"));
            }
            else
            {
                parts.Add($"{key}: {ValueText(value)}");
            }
        }

        return parts.Count == 1
            ? $"schema violation ({parts[0]})"
            : string.Create(CultureInfo.InvariantCulture, $"{parts.Count} schema violations ({string.Join("; ", parts)})");
    }

    private static IEnumerable<KeyValuePair<ErrorKey, ErrorValue>> Sorted(IEnumerable<KeyValuePair<ErrorKey, ErrorValue>> entries) =>
        entries.OrderBy(static entry => entry.Key.IsIndex ? 0 : 1)
            .ThenBy(static entry => entry.Key.Index)
            .ThenBy(static entry => entry.Key.Name, StringComparer.Ordinal);

    private static string ValueText(ErrorValue value) => value switch
    {
        ErrorMessage message => message.Text,
        ErrorTree tree when tree.ToJson() is JsonObject table => LuaPrettyText.Write(table),
        _ => value.ToString() ?? "",
    };
}

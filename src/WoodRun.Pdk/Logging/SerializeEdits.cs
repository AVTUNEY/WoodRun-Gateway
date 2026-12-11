using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Pdk.Logging;

internal static class SerializeEdits
{
    public static void Apply(JsonObject root, IEnumerable<SerializeValue> edits)
    {
        foreach (var edit in edits)
        {
            var keys = Split(edit.Key);
            var node = root;
            foreach (var key in keys.Take(keys.Count - 1))
            {
                if (node[key] is null && !node.ContainsKey(key))
                {
                    if (edit.Mode == SerializeMode.Replace)
                    {
                        node = null;
                        break;
                    }

                    node[key] = new JsonObject();
                }

                node = node[key] as JsonObject
                    ?? throw new InvalidOperationException($"The key '{edit.Key}' could not be used as a serialize value. Subkey '{key}' is not a table.");
            }

            if (node is not null)
            {
                Write(node, keys[^1], edit);
            }
        }
    }

    private static void Write(JsonObject node, string key, SerializeValue edit)
    {
        var exists = node[key] is not null;
        if (edit.Mode == SerializeMode.Set || (edit.Mode == SerializeMode.Add && !exists) || (edit.Mode == SerializeMode.Replace && exists))
        {
            if (edit.Value is null)
            {
                node.Remove(key);
                return;
            }

            node[key] = edit.Value.DeepClone();
        }
    }

    private static List<string> Split(string key)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        for (var index = 0; index < key.Length; index++)
        {
            if (key[index] == '.' && index > 0 && key[index - 1] != '\\')
            {
                parts.Add(current.ToString().Replace("\\.", ".", StringComparison.Ordinal));
                current.Clear();
                continue;
            }

            current.Append(key[index]);
        }

        parts.Add(current.ToString().Replace("\\.", ".", StringComparison.Ordinal));
        return parts;
    }
}

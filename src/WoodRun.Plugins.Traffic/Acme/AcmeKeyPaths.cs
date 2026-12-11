using System.Text.Json.Nodes;

namespace WoodRun.Plugins.Traffic.Acme;

internal static class AcmeKeyPaths
{
    public static string Escape(string key) => key.Replace('/', '-');

    public static IReadOnlyList<string> LastSegments(JsonArray? keys, string? prefix)
    {
        var found = new List<string>();
        foreach (var key in keys ?? [])
        {
            if (key is not JsonValue value || !value.TryGetValue<string>(out var path))
            {
                continue;
            }

            var segment = path[(path.LastIndexOf('/') + 1)..];
            if (segment.Length > 0 && segment.StartsWith(prefix ?? "", StringComparison.Ordinal))
            {
                found.Add(segment);
            }
        }

        return found;
    }
}

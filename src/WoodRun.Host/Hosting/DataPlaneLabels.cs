using System.Collections.Immutable;
using System.Text.Json.Nodes;

namespace WoodRun.Host.Hosting;

internal static class DataPlaneLabels
{
    public static JsonObject Parse(ImmutableArray<string> labels)
    {
        var parsed = new JsonObject();
        foreach (var label in labels.IsDefault ? [] : labels)
        {
            var separator = label.IndexOf(':', StringComparison.Ordinal);
            if (separator > 0)
            {
                parsed[label[..separator]] = label[(separator + 1)..];
            }
        }

        return parsed;
    }
}

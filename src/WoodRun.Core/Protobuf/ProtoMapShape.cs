using System.Globalization;
using System.Text.Json.Nodes;

namespace WoodRun.Core.Protobuf;

internal static class ProtoMapShape
{
    private const int SparseRatio = 2;
    private const int SafeLength = 10;

    public static JsonNode Shape(JsonObject map)
    {
        if (map.Count == 0)
        {
            return map;
        }

        var maximum = 0L;
        foreach (var (key, _) in map)
        {
            if (!long.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var index) || index < 1)
            {
                return map;
            }

            maximum = Math.Max(maximum, index);
        }

        return maximum > map.Count * SparseRatio && maximum > SafeLength ? map : ToArray(map, maximum);
    }

    private static JsonArray ToArray(JsonObject map, long maximum)
    {
        var items = new Dictionary<long, JsonNode?>();
        foreach (var (key, value) in map)
        {
            items[long.Parse(key, CultureInfo.InvariantCulture)] = value;
        }

        map.Clear();
        var array = new JsonArray();
        for (var index = 1L; index <= maximum; index++)
        {
            array.Add(items.GetValueOrDefault(index));
        }

        return array;
    }
}

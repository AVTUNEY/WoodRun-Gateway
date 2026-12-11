namespace WoodRun.Pdk.Aws;

internal static class AwsIniFile
{
    public static IReadOnlyDictionary<string, string> Read(string text, string section)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        var current = "";
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                current = line[1..^1].Trim();
                continue;
            }

            var equals = line.IndexOf('=', StringComparison.Ordinal);
            if (current == section && equals > 0 && line[0] is not ('#' or ';'))
            {
                values[line[..equals].Trim()] = line[(equals + 1)..].Trim();
            }
        }

        return values;
    }
}

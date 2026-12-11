namespace WoodRun.Admin.Node;

internal static class ExtensionPath
{
    private const char ParameterPrefix = ':';

    public static bool TryMatch(string template, string[] segments, out Dictionary<string, string>? parameters)
    {
        parameters = null;
        var parts = template.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != segments.Length)
        {
            return false;
        }

        for (var index = 0; index < parts.Length; index++)
        {
            if (parts[index].StartsWith(ParameterPrefix))
            {
                (parameters ??= new(StringComparer.Ordinal))[parts[index][1..]] = Uri.UnescapeDataString(segments[index]);
            }
            else if (!string.Equals(parts[index], segments[index], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}

namespace WoodRun.Configuration.Files;

internal static class PathNormalizer
{
    private const char Separator = '/';
    private const string CurrentDirectory = ".";
    private const string ParentDirectory = "..";

    public static string Absolute(string workingDirectory, string path)
    {
        var combined = path.StartsWith(Separator) ? path : workingDirectory + Separator + path;
        var segments = new List<string>();
        foreach (var segment in combined.Split(Separator))
        {
            AppendSegment(segments, segment);
        }

        return Separator + string.Join(Separator, segments);
    }

    public static string Join(string directory, params string[] parts) =>
        string.Join(Separator, [directory.TrimEnd(Separator), .. parts]);

    private static void AppendSegment(List<string> segments, string segment)
    {
        if (segment.Length == 0 || segment == CurrentDirectory)
        {
            return;
        }

        if (segment == ParentDirectory)
        {
            if (segments.Count > 0)
            {
                segments.RemoveAt(segments.Count - 1);
            }

            return;
        }

        segments.Add(segment);
    }
}

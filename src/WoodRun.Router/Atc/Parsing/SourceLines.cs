namespace WoodRun.Router.Atc.Parsing;

internal static class SourceLines
{
    public static string LineAt(string input, int position)
    {
        if (input.Length == 0)
        {
            return "";
        }

        var start = position == 0 ? 0 : input.LastIndexOf('\n', Math.Min(position, input.Length) - 1) + 1;
        return input[start..LineEnd(input, position)];
    }

    public static IReadOnlyList<string> LinesOf(string input, int start, int end)
    {
        var lines = new List<string>();
        var lineStart = start == 0 ? 0 : input.LastIndexOf('\n', start - 1) + 1;
        while (true)
        {
            var lineEnd = LineEnd(input, lineStart);
            lines.Add(input[lineStart..lineEnd]);
            if (lineEnd >= end || lineEnd >= input.Length)
            {
                return lines;
            }

            lineStart = lineEnd;
        }
    }

    public static string Visualize(string line) => line.Replace("\r", "␍", StringComparison.Ordinal).Replace("\n", "␊", StringComparison.Ordinal);

    public static string StripBreaks(string line) => line.Replace("\r", "", StringComparison.Ordinal).Replace("\n", "", StringComparison.Ordinal);

    private static int LineEnd(string input, int position)
    {
        if (position == input.Length - 1)
        {
            return input.Length;
        }

        var newline = input.IndexOf('\n', Math.Min(position, input.Length));
        return newline < 0 ? input.Length : newline + 1;
    }
}

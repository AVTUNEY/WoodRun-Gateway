using WoodRun.Llm.Filters;
namespace WoodRun.Llm.SharedFilters;

internal static class AcceptEncoding
{
    private const string Gzip = "gzip";

    public static bool AcceptsGzip(string? header)
    {
        if (header is null)
        {
            return false;
        }

        var index = header.IndexOf(Gzip, StringComparison.Ordinal);
        while (index >= 0)
        {
            var before = index == 0 || !char.IsAsciiLetter(header[index - 1]);
            var afterIndex = index + Gzip.Length;
            var after = afterIndex == header.Length || !char.IsAsciiLetter(header[afterIndex]);
            if (before && after)
            {
                return true;
            }

            index = header.IndexOf(Gzip, index + 1, StringComparison.Ordinal);
        }

        return false;
    }
}

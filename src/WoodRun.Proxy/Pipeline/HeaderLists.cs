namespace WoodRun.Proxy.Pipeline;

internal static class HeaderLists
{
    public static IEnumerable<string> Tokens(string? value) =>
        value is null
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(static token => token.ToLowerInvariant());

    public static bool Contains(string? value, string token) => Tokens(value).Contains(token, StringComparer.Ordinal);
}

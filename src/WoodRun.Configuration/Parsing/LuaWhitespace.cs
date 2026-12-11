namespace WoodRun.Configuration.Parsing;

internal static class LuaWhitespace
{
    private const string Characters = " \t\n\v\f\r";

    public static string Strip(string value) => value.AsSpan().Trim(Characters).ToString();

    public static string StripStart(string value) => value.AsSpan().TrimStart(Characters).ToString();

    public static string StripEnd(string value) => value.AsSpan().TrimEnd(Characters).ToString();

    public static bool IsWhitespace(char character) => Characters.Contains(character, StringComparison.Ordinal);

    public static bool IsBlank(string value) => StripStart(value).Length == 0;
}

namespace WoodRun.Router.Atc.Parsing;

internal static class RustRegexErrorText
{
    public static string Format(string pattern, string message) => $"regex parse error:\n    {pattern}\nerror: {message}";
}

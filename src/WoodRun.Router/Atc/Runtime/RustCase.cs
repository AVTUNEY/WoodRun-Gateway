using System.Text;

namespace WoodRun.Router.Atc.Runtime;

internal static class RustCase
{
    private const char CapitalDottedI = 'İ';
    private const char CapitalSigma = 'Σ';
    private const string DottedSmallI = "i̇";

    public static string ToLower(string text)
    {
        if (!text.Contains(CapitalDottedI, StringComparison.Ordinal) && !text.Contains(CapitalSigma, StringComparison.Ordinal))
        {
            return text.ToLowerInvariant();
        }

        var builder = new StringBuilder(text.Length + 1);
        for (var index = 0; index < text.Length; index++)
        {
            builder.Append(text[index] switch
            {
                CapitalDottedI => DottedSmallI,
                CapitalSigma => IsFinalSigma(text, index) ? "ς" : "σ",
                var other => char.ToLowerInvariant(other).ToString(),
            });
        }

        return builder.ToString();
    }

    private static bool IsFinalSigma(string text, int index)
    {
        var before = index > 0 && char.IsLetter(text[index - 1]);
        var after = index + 1 < text.Length && char.IsLetter(text[index + 1]);
        return before && !after;
    }
}

using System.Text.RegularExpressions;

namespace WoodRun.Llm.Drivers.Bedrock;

internal static partial class BedrockSystemRoles
{
    public static bool IsUnsupported(string? modelName) => modelName is not null && UnsupportedPatterns().IsMatch(modelName);

    [GeneratedRegex("amazon.titan|cohere.command.*?text|cohere.command.*?light.*?text|mistral.mistral.*?7b.*?instruct|mistral.mixtral.*?8x7b.*?instruct", RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex UnsupportedPatterns();
}

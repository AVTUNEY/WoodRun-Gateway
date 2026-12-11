using System.Globalization;
using System.Text;

namespace WoodRun.Plugins.Auth.OAuth2;

internal sealed record OAuth2PhcString(string Digest, int? Iterations, int? HashLength, byte[]? Salt, byte[]? Hash)
{
    private const char Separator = '$';
    private const int MaximumParts = 6;
    private const int MinimumCount = 2;
    private const int MaximumCount = 5;
    private const string IterationsParameter = "i";
    private const string LengthParameter = "l";

    public static OAuth2PhcString? Parse(string phc)
    {
        var parts = phc.Split(Separator, MaximumParts);
        if (parts.Length is < MinimumCount or > MaximumCount)
        {
            return null;
        }

        var dash = parts[1].IndexOf('-', StringComparison.Ordinal);
        var digest = dash < 0 ? "" : parts[1][(dash + 1)..].Trim();
        var parameters = parts.Length > 2 ? Parameters(parts[2]) : [];
        if (parameters is null)
        {
            return null;
        }

        var salt = parts.Length > 3 ? Bytes(parts[3]) : null;
        var hash = parts.Length > 4 ? Bytes(parts[4]) : null;
        return new OAuth2PhcString(digest, Number(parameters, IterationsParameter), Number(parameters, LengthParameter), salt, hash);
    }

    private static Dictionary<string, string>? Parameters(string text)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var parameter in text.Split(','))
        {
            var pair = parameter.Split('=', 3);
            if (pair.Length == 3)
            {
                return null;
            }

            if (pair.Length == 2)
            {
                parameters[pair[0].Trim()] = pair[1].Trim();
            }
        }

        return parameters;
    }

    private static int? Number(Dictionary<string, string> parameters, string name) =>
        parameters.TryGetValue(name, out var text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static byte[] Bytes(string text) => OAuth2Base64.Decode(text) ?? Encoding.UTF8.GetBytes(text);
}

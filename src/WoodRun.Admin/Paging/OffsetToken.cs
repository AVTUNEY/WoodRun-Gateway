namespace WoodRun.Admin.Paging;

internal static class OffsetToken
{
    private const char Padding = '=';
    private const int QuantumLength = 4;

    public static string Encode(byte[] key)
    {
        var terminated = new byte[key.Length + 1];
        key.CopyTo(terminated, 0);
        return Convert.ToBase64String(terminated).TrimEnd(Padding);
    }

    public static byte[]? Decode(string token)
    {
        var end = token.IndexOf(Padding, StringComparison.Ordinal);
        var body = end < 0 ? token : token[..end];
        if (body.Length % QuantumLength == 1 || !body.All(IsBase64Character))
        {
            return null;
        }

        var padded = body.PadRight(body.Length + ((QuantumLength - (body.Length % QuantumLength)) % QuantumLength), Padding);
        return Convert.FromBase64String(padded);
    }

    private static bool IsBase64Character(char character) =>
        char.IsAsciiLetterOrDigit(character) || character is '+' or '/';
}

namespace WoodRun.Plugins.Auth.Jwt;

internal static class Base64Url
{
    public static byte[]? Decode(string? input)
    {
        if (input is null)
        {
            return null;
        }

        var end = input.IndexOf('=', StringComparison.Ordinal);
        var data = end < 0 ? input : input[..end];
        if (data.Length % 4 == 1 || data.Any(static character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_')))
        {
            return null;
        }

        var standard = data.Replace('-', '+').Replace('_', '/');
        standard += (standard.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => "",
        };
        return Convert.FromBase64String(standard);
    }
}

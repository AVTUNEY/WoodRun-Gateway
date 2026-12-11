using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.Session;

internal static class SessionSecrets
{
    private const int SecretBytes = 32;

    public static string Generate()
    {
        var encoded = Convert.ToBase64String(RandomNumberGenerator.GetBytes(SecretBytes));
        return encoded
            .Replace('/', RandomCharacter('0', '9'))
            .Replace('+', RandomCharacter('A', 'Z'))
            .Replace('=', RandomCharacter('a', 'z'));
    }

    private static char RandomCharacter(char first, char last) => (char)RandomNumberGenerator.GetInt32(first, last + 1);
}

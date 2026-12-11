using System.Security.Cryptography;

namespace WoodRun.Plugins.Auth.OAuth2;

internal static class OAuth2RandomString
{
    private const int Length = 32;
    private const int ByteCount = 24;

    public static string Next()
    {
        var encoded = Convert.ToBase64String(RandomNumberGenerator.GetBytes(ByteCount));
        return string.Create(Length, encoded, static (buffer, source) =>
        {
            for (var index = 0; index < buffer.Length; index++)
            {
                buffer[index] = source[index] switch
                {
                    '/' => (char)RandomNumberGenerator.GetInt32('A', 'Z' + 1),
                    '+' => (char)RandomNumberGenerator.GetInt32('a', 'z' + 1),
                    var character => character,
                };
            }
        });
    }
}

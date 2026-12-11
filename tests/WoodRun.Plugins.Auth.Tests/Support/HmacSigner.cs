using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Tests.Support;

internal static class HmacSigner
{
    public static DateTimeOffset Now { get; } = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    public static string Date { get; } = Now.ToString("r", CultureInfo.InvariantCulture);

    public static string Sha1(string secret, string signingString) => Sign(HashAlgorithmName.SHA1, secret, signingString);

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "CA5350", Justification = "Clients may sign with hmac-sha1, so the tests do too.")]
    public static string Sign(HashAlgorithmName algorithm, string secret, string signingString)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var data = Encoding.UTF8.GetBytes(signingString);
        var digest = algorithm.Name switch
        {
            "SHA1" => HMACSHA1.HashData(key, data),
            "SHA256" => HMACSHA256.HashData(key, data),
            "SHA384" => HMACSHA384.HashData(key, data),
            _ => HMACSHA512.HashData(key, data),
        };
        return Convert.ToBase64String(digest);
    }

    public static string Digest(string body) => "SHA-256=" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
}

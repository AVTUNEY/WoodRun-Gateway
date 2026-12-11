using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace WoodRun.Llm.Drivers.Gemini;

public static class GcpJwtAssertion
{
    public const string Scope = "https://www.googleapis.com/auth/cloud-platform";
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private static readonly string _header = Base64Url.EncodeToString("""{"alg":"RS256","typ":"JWT"}"""u8);

    public static string Create(GcpServiceAccount account, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(account);
        var issuedAt = now.ToUnixTimeSeconds();
        var claims = new JsonObject
        {
            ["iss"] = account.ClientEmail,
            ["scope"] = Scope,
            ["aud"] = account.TokenUri,
            ["iat"] = issuedAt,
            ["exp"] = issuedAt + (long)Lifetime.TotalSeconds,
        };
        var signingInput = string.Concat(_header, ".", Base64Url.EncodeToString(Encoding.UTF8.GetBytes(claims.ToJsonString())));
        using var rsa = RSA.Create();
        rsa.ImportFromPem(account.PrivateKey);
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return string.Concat(signingInput, ".", Base64Url.EncodeToString(signature));
    }
}

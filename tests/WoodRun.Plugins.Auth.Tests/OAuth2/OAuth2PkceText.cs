using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.Tests.OAuth2;

internal static class OAuth2PkceText
{
    public static string Challenge(string verifier) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(verifier))).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

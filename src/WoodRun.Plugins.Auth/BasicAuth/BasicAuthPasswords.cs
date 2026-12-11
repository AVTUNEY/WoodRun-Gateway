using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Auth.BasicAuth;

internal static class BasicAuthPasswords
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Security", "CA5350", Justification = "Stored basic-auth credentials use salted SHA-1 hex digests; the format is part of the declarative and database contract.")]
    public static string Hash(string consumerId, string? password) =>
        Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes((password ?? "") + consumerId)));
}

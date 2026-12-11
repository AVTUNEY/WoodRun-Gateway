using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Declarative.Parsing;

public static class ConfigurationHash
{
    public const string Empty = "00000000000000000000000000000000";

    [SuppressMessage("Security", "CA5351", Justification = "The configuration hash is an MD5 digest by contract; it detects changes and protects nothing.")]
    public static string Of(string contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        return Convert.ToHexStringLower(MD5.HashData(Encoding.UTF8.GetBytes(contents)));
    }
}

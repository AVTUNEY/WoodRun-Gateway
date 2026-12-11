using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Core.Ids;

public static class UuidV5
{
    private const int UuidLength = 16;
    private const int VersionIndex = 6;
    private const int VariantIndex = 8;
    private const byte VersionMask = 0x0F;
    private const byte VersionBits = 0x50;
    private const byte VariantMask = 0x3F;
    private const byte VariantBits = 0x80;

    [SuppressMessage("Security", "CA5350", Justification = "RFC 4122 version 5 UUIDs are defined over SHA-1; the hash names an entity and protects nothing.")]
    public static string Create(string namespaceId, string name)
    {
        ArgumentNullException.ThrowIfNull(namespaceId);
        ArgumentNullException.ThrowIfNull(name);
        var namespaceBytes = ParseNamespace(namespaceId);
        var nameBytes = Encoding.UTF8.GetBytes(name);
        var hash = SHA1.HashData([.. namespaceBytes, .. nameBytes]);
        hash[VersionIndex] = (byte)((hash[VersionIndex] & VersionMask) | VersionBits);
        hash[VariantIndex] = (byte)((hash[VariantIndex] & VariantMask) | VariantBits);
        return Format(hash.AsSpan(0, UuidLength));
    }

    private static byte[] ParseNamespace(string namespaceId)
    {
        var hex = namespaceId.Replace("-", "", StringComparison.Ordinal);
        if (hex.Length != UuidLength * 2)
        {
            throw new ArgumentException("namespace must be a valid UUID", nameof(namespaceId));
        }

        return Convert.FromHexString(hex);
    }

    private static string Format(ReadOnlySpan<byte> bytes)
    {
        var hex = Convert.ToHexStringLower(bytes);
        return string.Create(CultureInfo.InvariantCulture, $"{hex[..8]}-{hex[8..12]}-{hex[12..16]}-{hex[16..20]}-{hex[20..]}");
    }
}

using System.Security.Cryptography;

namespace WoodRun.Schema.Typedefs.Crypto;

internal static class PemKeyLoader
{
    private static readonly string[] _publicLabels = ["PUBLIC KEY", "RSA PUBLIC KEY"];
    private static readonly string[] _privateLabels = ["PRIVATE KEY", "RSA PRIVATE KEY", "EC PRIVATE KEY"];

    public static byte[]? LoadPublicKeyInfo(string pem, KeyKinds accepted)
    {
        var label = FindKeyLabel(pem);
        if (label is null || !Accepts(label, accepted))
        {
            return null;
        }

        return TryImport(pem, RSA.Create) ?? TryImport(pem, ECDsa.Create);
    }

    private static string? FindKeyLabel(string pem)
    {
        var remaining = pem.AsSpan();
        while (PemEncoding.TryFind(remaining, out var fields))
        {
            var label = remaining[fields.Label].ToString();
            if (_publicLabels.Contains(label) || _privateLabels.Contains(label))
            {
                return label;
            }

            remaining = remaining[fields.Location.End..];
        }

        return null;
    }

    private static bool Accepts(string label, KeyKinds accepted) =>
        _publicLabels.Contains(label) ? accepted.HasFlag(KeyKinds.Public) : accepted.HasFlag(KeyKinds.Private);

    private static byte[]? TryImport<T>(string pem, Func<T> create)
        where T : AsymmetricAlgorithm
    {
        using var key = create();
        try
        {
            key.ImportFromPem(pem);
            return key.ExportSubjectPublicKeyInfo();
        }
        catch (Exception exception) when (exception is ArgumentException or CryptographicException)
        {
            return null;
        }
    }
}

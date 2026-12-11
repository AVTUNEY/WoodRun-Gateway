using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthSignature
{
    private const int MaximumDigestLength = 64;
    private const int InitialSigningCapacity = 256;
    private const string Sha1 = "hmac-sha1";
    private const string Sha256 = "hmac-sha256";
    private const string Sha384 = "hmac-sha384";

    public static bool Matches(PluginContext context, HmacAuthParameters parameters, byte[] secret)
    {
        Span<byte> computed = stackalloc byte[MaximumDigestLength];
        Span<byte> received = stackalloc byte[MaximumDigestLength];
        var length = Compute(context, parameters, secret, computed);
        return HmacAuthBase64.TryDecode(parameters.Signature, received, out var decoded)
            && CryptographicOperations.FixedTimeEquals(computed[..length], received[..decoded]);
    }

    private static int Compute(PluginContext context, HmacAuthParameters parameters, byte[] secret, Span<byte> digest)
    {
        var text = new HmacAuthText(InitialSigningCapacity);
        byte[]? data = null;
        try
        {
            HmacAuthSigningString.Write(context, parameters.Headers, ref text);
            var chars = text.Written;
            data = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetMaxByteCount(chars.Length));
            var size = Encoding.UTF8.GetBytes(chars, data);
            return Hash(parameters.Algorithm, secret, data.AsSpan(0, size), digest);
        }
        finally
        {
            text.Release();
            if (data is not null)
            {
                ArrayPool<byte>.Shared.Return(data);
            }
        }
    }

    [SuppressMessage("Security", "CA5350", Justification = "hmac-sha1 is one of the signature algorithms clients may choose; the wire format is part of the plugin contract.")]
    private static int Hash(string algorithm, ReadOnlySpan<byte> secret, ReadOnlySpan<byte> data, Span<byte> digest) => algorithm switch
    {
        Sha1 => HMACSHA1.HashData(secret, data, digest),
        Sha256 => HMACSHA256.HashData(secret, data, digest),
        Sha384 => HMACSHA384.HashData(secret, data, digest),
        _ => HMACSHA512.HashData(secret, data, digest),
    };
}

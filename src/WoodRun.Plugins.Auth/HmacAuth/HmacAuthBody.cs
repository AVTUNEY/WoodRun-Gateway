using System.Security.Cryptography;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Auth.HmacAuth;

internal static class HmacAuthBody
{
    private const string DigestHeader = "digest";
    private const string Sha256Prefix = "SHA-256=";
    private const int EncodedSha256Length = 44;

    public static async ValueTask<bool> IsValidAsync(PluginContext context)
    {
        var body = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        return context.Request.GetHeader(DigestHeader) is { } received ? Matches(body, received) : body.Length == 0;
    }

    private static bool Matches(byte[] body, string received)
    {
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        Span<char> encoded = stackalloc char[EncodedSha256Length];
        SHA256.HashData(body, hash);
        Convert.TryToBase64Chars(hash, encoded, out var written);
        var digest = received.AsSpan();
        return digest.StartsWith(Sha256Prefix, StringComparison.Ordinal)
            && digest[Sha256Prefix.Length..].SequenceEqual(encoded[..written]);
    }
}

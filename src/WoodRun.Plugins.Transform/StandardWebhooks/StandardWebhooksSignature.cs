using System.Buffers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal static class StandardWebhooksSignature
{
    private const string VersionPrefix = "v1,";
    private const byte Separator = (byte)'.';
    private const int SignatureLength = 47;

    public static bool Matches(string received, byte[] secret, string id, double timestamp, byte[] body)
    {
        Span<char> expected = stackalloc char[SignatureLength];
        Write(secret, id, timestamp, body, expected);
        return CryptographicOperations.FixedTimeEquals(MemoryMarshal.AsBytes(expected), MemoryMarshal.AsBytes(received.AsSpan()));
    }

    private static void Write(byte[] secret, string id, double timestamp, byte[] body, Span<char> destination)
    {
        Span<byte> hash = stackalloc byte[HMACSHA256.HashSizeInBytes];
        Hash(secret, id, timestamp, body, hash);
        VersionPrefix.CopyTo(destination);
        Convert.TryToBase64Chars(hash, destination[VersionPrefix.Length..], out _);
    }

    private static void Hash(byte[] secret, string id, double timestamp, byte[] body, Span<byte> hash)
    {
        Span<char> timestampText = stackalloc char[StandardWebhooksTimestamp.MaximumTextLength];
        var timestampLength = StandardWebhooksTimestamp.Format(timestamp, timestampText);
        var idLength = Encoding.UTF8.GetByteCount(id);
        var message = ArrayPool<byte>.Shared.Rent(idLength + timestampLength + body.Length + 2);
        try
        {
            var written = Encoding.UTF8.GetBytes(id, message);
            message[written++] = Separator;
            written += Encoding.UTF8.GetBytes(timestampText[..timestampLength], message.AsSpan(written));
            message[written++] = Separator;
            body.CopyTo(message, written);
            HMACSHA256.HashData(secret, message.AsSpan(0, written + body.Length), hash);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(message);
        }
    }
}

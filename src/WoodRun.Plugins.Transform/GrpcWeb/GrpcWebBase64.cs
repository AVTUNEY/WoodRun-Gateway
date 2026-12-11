using System.Buffers;
using System.Buffers.Text;

namespace WoodRun.Plugins.Transform.GrpcWeb;

internal static class GrpcWebBase64
{
    private const byte Padding = (byte)'=';
    private const int QuantumLength = 4;

    private static readonly SearchValues<byte> _alphabet = SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"u8);

    public static byte[]? Decode(ReadOnlySpan<byte> text)
    {
        var end = text.IndexOf(Padding);
        var digits = end < 0 ? text : text[..end];
        if (digits.Length % QuantumLength == 1 || digits.ContainsAnyExcept(_alphabet))
        {
            return null;
        }

        var padded = new byte[digits.Length + ((QuantumLength - (digits.Length % QuantumLength)) % QuantumLength)];
        digits.CopyTo(padded);
        padded.AsSpan(digits.Length).Fill(Padding);
        var output = new byte[Base64.GetMaxDecodedFromUtf8Length(padded.Length)];
        var status = Base64.DecodeFromUtf8(padded, output, out _, out var written);
        return status == OperationStatus.Done ? output[..written] : null;
    }

    public static byte[] Encode(ReadOnlySpan<byte> bytes)
    {
        var output = new byte[Base64.GetMaxEncodedToUtf8Length(bytes.Length)];
        Base64.EncodeToUtf8(bytes, output, out _, out var written);
        return output[..written];
    }
}

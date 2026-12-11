using System.Text;

namespace WoodRun.Core.Tools;

public static class Utf8Text
{
    private const int AsciiLimit = 0x80;
    private const int TwoByteLimit = 0x800;
    private const int ContinuationMask = 0x3F;
    private const int ContinuationMarker = 0x80;
    private const int TwoByteMarker = 0xC0;
    private const int ThreeByteMarker = 0xE0;

    public static byte[] ToBytes(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var bytes = new List<byte>(text.Length);
        for (var position = 0; position < text.Length; position++)
        {
            if (char.IsHighSurrogate(text[position]) && position + 1 < text.Length && char.IsLowSurrogate(text[position + 1]))
            {
                bytes.AddRange(Encoding.UTF8.GetBytes(text.Substring(position, 2)));
                position++;
                continue;
            }

            AppendCodeUnit(bytes, text[position]);
        }

        return [.. bytes];
    }

    public static int? FindInvalidPosition(string text)
    {
        var bytes = ToBytes(text);
        var position = 0;
        while (position < bytes.Length)
        {
            var length = Utf8SequenceRules.SequenceLength(bytes, position);
            if (length == 0)
            {
                return position + 1;
            }

            position += length;
        }

        return null;
    }

    public static bool IsValid(string text) => FindInvalidPosition(text) is null;

    private static void AppendCodeUnit(List<byte> bytes, char character)
    {
        int value = character;
        if (value < AsciiLimit)
        {
            bytes.Add((byte)value);
        }
        else if (value < TwoByteLimit)
        {
            bytes.Add((byte)(TwoByteMarker | (value >> 6)));
            bytes.Add((byte)(ContinuationMarker | (value & ContinuationMask)));
        }
        else
        {
            bytes.Add((byte)(ThreeByteMarker | (value >> 12)));
            bytes.Add((byte)(ContinuationMarker | ((value >> 6) & ContinuationMask)));
            bytes.Add((byte)(ContinuationMarker | (value & ContinuationMask)));
        }
    }
}

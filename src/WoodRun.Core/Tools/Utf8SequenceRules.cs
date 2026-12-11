namespace WoodRun.Core.Tools;

internal static class Utf8SequenceRules
{
    private static readonly ByteRange[][] _sequences =
    [
        [new(0x00, 0x7F)],
        [new(0xC2, 0xDF), new(0x7B, 0xBF)],
        [new(0xE0, 0xE0), new(0xA0, 0xBF), new(0x80, 0xBF)],
        [new(0xE1, 0xEC), new(0x80, 0xBF), new(0x80, 0xBF)],
        [new(0xED, 0xED), new(0x80, 0x9F), new(0x80, 0xBF)],
        [new(0xEE, 0xEF), new(0x80, 0xBF), new(0x80, 0xBF)],
        [new(0xF0, 0xF0), new(0x90, 0xBF), new(0x80, 0xBF), new(0x80, 0xBF)],
        [new(0xF1, 0xF3), new(0x80, 0xBF), new(0x80, 0xBF), new(0x80, 0xBF)],
        [new(0xF4, 0xF4), new(0x80, 0x8F), new(0x80, 0xBF), new(0x80, 0xBF)],
    ];

    public static int SequenceLength(byte[] bytes, int position)
    {
        foreach (var sequence in _sequences)
        {
            if (Matches(sequence, bytes, position))
            {
                return sequence.Length;
            }
        }

        return 0;
    }

    private static bool Matches(ByteRange[] sequence, byte[] bytes, int position)
    {
        if (position + sequence.Length > bytes.Length)
        {
            return false;
        }

        for (var offset = 0; offset < sequence.Length; offset++)
        {
            if (!sequence[offset].Contains(bytes[position + offset]))
            {
                return false;
            }
        }

        return true;
    }

    private readonly record struct ByteRange(byte Min, byte Max)
    {
        public bool Contains(byte value) => value >= Min && value <= Max;
    }
}

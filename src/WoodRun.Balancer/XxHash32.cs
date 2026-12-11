using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace WoodRun.Balancer;

public static class XxHash32
{
    private const uint Prime1 = 2654435761U;
    private const uint Prime2 = 2246822519U;
    private const uint Prime3 = 3266489917U;
    private const uint Prime4 = 668265263U;
    private const uint Prime5 = 374761393U;
    private const int StripeLength = 16;

    public static uint Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));

    public static uint Hash(ReadOnlySpan<byte> data, uint seed = 0)
    {
        var index = 0;
        var hash = data.Length >= StripeLength ? Stripes(data, seed, ref index) : seed + Prime5;
        hash += (uint)data.Length;
        for (; index + 4 <= data.Length; index += 4)
        {
            hash = BitOperations.RotateLeft(hash + (BinaryPrimitives.ReadUInt32LittleEndian(data[index..]) * Prime3), 17) * Prime4;
        }

        for (; index < data.Length; index++)
        {
            hash = BitOperations.RotateLeft(hash + (data[index] * Prime5), 11) * Prime1;
        }

        hash ^= hash >> 15;
        hash *= Prime2;
        hash ^= hash >> 13;
        hash *= Prime3;
        return hash ^ (hash >> 16);
    }

    private static uint Stripes(ReadOnlySpan<byte> data, uint seed, ref int index)
    {
        var v1 = seed + Prime1 + Prime2;
        var v2 = seed + Prime2;
        var v3 = seed;
        var v4 = seed - Prime1;
        for (; index + StripeLength <= data.Length; index += StripeLength)
        {
            v1 = Round(v1, BinaryPrimitives.ReadUInt32LittleEndian(data[index..]));
            v2 = Round(v2, BinaryPrimitives.ReadUInt32LittleEndian(data[(index + 4)..]));
            v3 = Round(v3, BinaryPrimitives.ReadUInt32LittleEndian(data[(index + 8)..]));
            v4 = Round(v4, BinaryPrimitives.ReadUInt32LittleEndian(data[(index + 12)..]));
        }

        return BitOperations.RotateLeft(v1, 1) + BitOperations.RotateLeft(v2, 7) + BitOperations.RotateLeft(v3, 12) + BitOperations.RotateLeft(v4, 18);
    }

    private static uint Round(uint accumulator, uint lane) => BitOperations.RotateLeft(accumulator + (lane * Prime2), 13) * Prime1;
}

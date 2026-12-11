namespace WoodRun.Core.Protobuf;

internal static class ProtoScalarCodec
{
    public static ProtoWireType WireTypeOf(ProtoValueKind kind) => kind switch
    {
        ProtoValueKind.Double or ProtoValueKind.Fixed64 or ProtoValueKind.SFixed64 => ProtoWireType.Fixed64,
        ProtoValueKind.Float or ProtoValueKind.Fixed32 or ProtoValueKind.SFixed32 => ProtoWireType.Fixed32,
        ProtoValueKind.String or ProtoValueKind.Bytes or ProtoValueKind.Message => ProtoWireType.LengthDelimited,
        _ => ProtoWireType.Varint,
    };

    public static ulong IntegerBits(ProtoValueKind kind, long value) => kind switch
    {
        ProtoValueKind.Int32 or ProtoValueKind.Enum => (ulong)(long)(int)value,
        ProtoValueKind.UInt32 or ProtoValueKind.Fixed32 or ProtoValueKind.SFixed32 => (uint)value,
        ProtoValueKind.SInt32 => (uint)(((int)value << 1) ^ ((int)value >> 31)),
        ProtoValueKind.SInt64 => (ulong)((value << 1) ^ (value >> 63)),
        _ => (ulong)value,
    };

    public static ulong FloatBits(ProtoValueKind kind, double value) =>
        kind == ProtoValueKind.Float ? BitConverter.SingleToUInt32Bits((float)value) : BitConverter.DoubleToUInt64Bits(value);

    public static double NumberFromBits(ProtoValueKind kind, ulong bits) => kind switch
    {
        ProtoValueKind.Int32 => (int)bits,
        ProtoValueKind.UInt32 or ProtoValueKind.Fixed32 => (uint)bits,
        ProtoValueKind.SFixed32 => (int)(uint)bits,
        ProtoValueKind.SInt32 => (int)((uint)bits >> 1) ^ -(int)((uint)bits & 1),
        ProtoValueKind.SInt64 => (long)(bits >> 1) ^ -(long)(bits & 1),
        ProtoValueKind.Int64 or ProtoValueKind.SFixed64 => (long)bits,
        ProtoValueKind.Float => BitConverter.UInt32BitsToSingle((uint)bits),
        ProtoValueKind.Double => BitConverter.UInt64BitsToDouble(bits),
        _ => bits,
    };

    public static void WriteValue(ProtoWireWriter writer, ProtoValueKind kind, ulong bits, byte[]? bytes)
    {
        switch (WireTypeOf(kind))
        {
            case ProtoWireType.Fixed32:
                writer.WriteFixed32((uint)bits);
                break;
            case ProtoWireType.Fixed64:
                writer.WriteFixed64(bits);
                break;
            case ProtoWireType.LengthDelimited:
                writer.WriteLengthDelimited(bytes);
                break;
            default:
                writer.WriteVarint(bits);
                break;
        }
    }
}

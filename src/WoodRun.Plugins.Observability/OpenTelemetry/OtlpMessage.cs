using WoodRun.Core.Protobuf;

namespace WoodRun.Plugins.Observability.OpenTelemetry;

internal sealed class OtlpMessage
{
    private readonly ProtoWireWriter _wire = new();

    public byte[] Bytes() => _wire.Written.ToArray();

    public void Reset() => _wire.Reset();

    public void Message(int field, OtlpMessage value) => Bytes(field, value._wire.Written);

    public void Text(int field, string value)
    {
        _wire.WriteTag(field, ProtoWireType.LengthDelimited);
        _wire.WriteUtf8(value);
    }

    public void Bytes(int field, ReadOnlySpan<byte> value)
    {
        _wire.WriteTag(field, ProtoWireType.LengthDelimited);
        _wire.WriteLengthDelimited(value);
    }

    public void Integer(int field, long value)
    {
        _wire.WriteTag(field, ProtoWireType.Varint);
        _wire.WriteVarint((ulong)value);
    }

    public void Fixed(int field, long value)
    {
        _wire.WriteTag(field, ProtoWireType.Fixed64);
        _wire.WriteFixed64((ulong)value);
    }
}

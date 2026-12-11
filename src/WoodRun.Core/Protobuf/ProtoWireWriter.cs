using System.Buffers;
using System.Buffers.Binary;
using System.Text;

namespace WoodRun.Core.Protobuf;

internal sealed class ProtoWireWriter
{
    private const int TagShift = 3;
    private const int VarintPayloadBits = 7;
    private const byte ContinuationBit = 0x80;

    private readonly ArrayBufferWriter<byte> _buffer = new();

    public int Length => _buffer.WrittenCount;

    public ReadOnlySpan<byte> Written => _buffer.WrittenSpan;

    public void Reset() => _buffer.ResetWrittenCount();

    public void WriteUtf8(string text)
    {
        var length = Encoding.UTF8.GetByteCount(text);
        WriteVarint((ulong)length);
        _buffer.Advance(Encoding.UTF8.GetBytes(text, _buffer.GetSpan(length)));
    }

    public void WriteTag(int number, ProtoWireType wireType) => WriteVarint(((ulong)(uint)number << TagShift) | (uint)wireType);

    public void WriteVarint(ulong value)
    {
        var span = _buffer.GetSpan(10);
        var index = 0;
        while (value >= ContinuationBit)
        {
            span[index++] = (byte)(value | ContinuationBit);
            value >>= VarintPayloadBits;
        }

        span[index++] = (byte)value;
        _buffer.Advance(index);
    }

    public void WriteFixed32(uint value)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer.GetSpan(sizeof(uint)), value);
        _buffer.Advance(sizeof(uint));
    }

    public void WriteFixed64(ulong value)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_buffer.GetSpan(sizeof(ulong)), value);
        _buffer.Advance(sizeof(ulong));
    }

    public void WriteLengthDelimited(ReadOnlySpan<byte> bytes)
    {
        WriteVarint((ulong)bytes.Length);
        _buffer.Write(bytes);
    }
}

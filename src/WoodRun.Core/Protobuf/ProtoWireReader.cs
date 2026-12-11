using System.Buffers.Binary;

namespace WoodRun.Core.Protobuf;

internal ref struct ProtoWireReader(ReadOnlySpan<byte> bytes)
{
    private const int MaximumVarintShift = 63;
    private const int VarintPayloadBits = 7;
    private const byte PayloadMask = 0x7F;
    private const byte ContinuationBit = 0x80;

    private readonly ReadOnlySpan<byte> _bytes = bytes;
    private int _position;

    public readonly bool AtEnd => _position >= _bytes.Length;

    public bool TryReadVarint(out ulong value)
    {
        value = 0;
        for (var shift = 0; shift <= MaximumVarintShift; shift += VarintPayloadBits)
        {
            if (_position >= _bytes.Length)
            {
                return false;
            }

            var current = _bytes[_position++];
            value |= (ulong)(current & PayloadMask) << shift;
            if ((current & ContinuationBit) == 0)
            {
                return true;
            }
        }

        return false;
    }

    public bool TryReadFixed32(out uint value)
    {
        value = 0;
        if (_bytes.Length - _position < sizeof(uint))
        {
            return false;
        }

        value = BinaryPrimitives.ReadUInt32LittleEndian(_bytes[_position..]);
        _position += sizeof(uint);
        return true;
    }

    public bool TryReadFixed64(out ulong value)
    {
        value = 0;
        if (_bytes.Length - _position < sizeof(ulong))
        {
            return false;
        }

        value = BinaryPrimitives.ReadUInt64LittleEndian(_bytes[_position..]);
        _position += sizeof(ulong);
        return true;
    }

    public bool TryReadLengthDelimited(out ReadOnlySpan<byte> value)
    {
        value = default;
        if (!TryReadVarint(out var length) || length > (ulong)(_bytes.Length - _position))
        {
            return false;
        }

        value = _bytes.Slice(_position, (int)length);
        _position += (int)length;
        return true;
    }

    public bool TrySkip(ProtoWireType wireType, int number) => wireType switch
    {
        ProtoWireType.Varint => TryReadVarint(out _),
        ProtoWireType.Fixed64 => TryReadFixed64(out _),
        ProtoWireType.LengthDelimited => TryReadLengthDelimited(out _),
        ProtoWireType.Fixed32 => TryReadFixed32(out _),
        ProtoWireType.StartGroup => TrySkipGroup(number),
        _ => false,
    };

    private bool TrySkipGroup(int number)
    {
        while (TryReadVarint(out var tag))
        {
            var wireType = (ProtoWireType)(tag & 7);
            var nested = (int)(tag >> 3);
            if (wireType == ProtoWireType.EndGroup)
            {
                return nested == number;
            }

            if (!TrySkip(wireType, nested))
            {
                return false;
            }
        }

        return false;
    }
}

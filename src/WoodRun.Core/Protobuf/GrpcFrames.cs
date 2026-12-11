using System.Buffers.Binary;

namespace WoodRun.Core.Protobuf;

public static class GrpcFrames
{
    public const int HeaderLength = 5;
    public const byte MessageFlag = 0x00;
    public const byte TrailerFlag = 0x80;

    public static byte[] Frame(byte flag, ReadOnlySpan<byte> message)
    {
        var frame = new byte[HeaderLength + message.Length];
        frame[0] = flag;
        BinaryPrimitives.WriteUInt32BigEndian(frame.AsSpan(1), (uint)message.Length);
        message.CopyTo(frame.AsSpan(HeaderLength));
        return frame;
    }

    public static bool TryUnframe(ReadOnlySpan<byte> body, out ReadOnlySpan<byte> message, out ReadOnlySpan<byte> rest)
    {
        message = default;
        rest = body;
        if (body.Length < HeaderLength)
        {
            return false;
        }

        var size = BinaryPrimitives.ReadUInt32BigEndian(body[1..]);
        if (size > (uint)(body.Length - HeaderLength))
        {
            return false;
        }

        message = body.Slice(HeaderLength, (int)size);
        rest = body[(HeaderLength + (int)size)..];
        return true;
    }
}

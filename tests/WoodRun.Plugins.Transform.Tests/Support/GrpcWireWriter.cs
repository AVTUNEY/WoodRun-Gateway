using System.Text;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class GrpcWireWriter
{
    private readonly List<byte> _output = [];

    public GrpcWireWriter Text(int number, string value)
    {
        if (value.Length > 0)
        {
            Bytes(number, Encoding.UTF8.GetBytes(value));
        }

        return this;
    }

    public GrpcWireWriter Integer(int number, long value)
    {
        if (value != 0)
        {
            Varint((ulong)number << 3);
            Varint((ulong)value);
        }

        return this;
    }

    public GrpcWireWriter Flag(int number, bool value) => Integer(number, value ? 1 : 0);

    public GrpcWireWriter Message(int number, GrpcWireWriter? message) => message is null ? this : Bytes(number, message.ToArray());

    public byte[] ToArray() => [.. _output];

    public static byte[] Frame(byte[] message) => [0, .. BitConverter.GetBytes(message.Length).Reverse(), .. message];

    private GrpcWireWriter Bytes(int number, byte[] bytes)
    {
        Varint(((ulong)number << 3) | 2);
        Varint((ulong)bytes.Length);
        _output.AddRange(bytes);
        return this;
    }

    private void Varint(ulong value)
    {
        while (value >= 0x80)
        {
            _output.Add((byte)(value | 0x80));
            value >>= 7;
        }

        _output.Add((byte)value);
    }
}

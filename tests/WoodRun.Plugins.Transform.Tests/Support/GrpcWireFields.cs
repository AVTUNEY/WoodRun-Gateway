using System.Text;

namespace WoodRun.Plugins.Transform.Tests.Support;

internal sealed class GrpcWireFields
{
    private const int LengthDelimited = 2;
    private const int Varint = 0;

    private readonly List<(int Number, ulong Value, byte[]? Bytes)> _fields = [];

    public static GrpcWireFields Parse(ReadOnlySpan<byte> data)
    {
        var fields = new GrpcWireFields();
        var position = 0;
        while (position < data.Length)
        {
            var tag = ReadVarint(data, ref position);
            var number = (int)(tag >> 3);
            var wireType = (int)(tag & 7);
            if (wireType == Varint)
            {
                fields._fields.Add((number, ReadVarint(data, ref position), null));
                continue;
            }

            if (wireType != LengthDelimited)
            {
                throw new InvalidDataException($"unexpected wire type {wireType}");
            }

            var length = (int)ReadVarint(data, ref position);
            fields._fields.Add((number, 0, data.Slice(position, length).ToArray()));
            position += length;
        }

        return fields;
    }

    public string Text(int number) => Last(number)?.Bytes is { } bytes ? Encoding.UTF8.GetString(bytes) : "";

    public IReadOnlyList<string> Texts(int number) =>
        [.. _fields.Where(field => field.Number == number && field.Bytes is not null).Select(static field => Encoding.UTF8.GetString(field.Bytes!))];

    public long Integer(int number) => (long)(Last(number)?.Value ?? 0);

    public bool Flag(int number) => Integer(number) != 0;

    public GrpcWireFields? Message(int number) => Last(number)?.Bytes is { } bytes ? Parse(bytes) : null;

    private (int Number, ulong Value, byte[]? Bytes)? Last(int number)
    {
        for (var index = _fields.Count - 1; index >= 0; index--)
        {
            if (_fields[index].Number == number)
            {
                return _fields[index];
            }
        }

        return null;
    }

    private static ulong ReadVarint(ReadOnlySpan<byte> data, ref int position)
    {
        var value = 0UL;
        for (var shift = 0; ; shift += 7)
        {
            var current = data[position++];
            value |= (ulong)(current & 0x7F) << shift;
            if ((current & 0x80) == 0)
            {
                return value;
            }
        }
    }
}

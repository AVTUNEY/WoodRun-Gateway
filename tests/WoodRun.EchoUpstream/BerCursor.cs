namespace WoodRun.EchoUpstream;

internal sealed class BerCursor(byte[] data)
{
    private int _position;

    public byte PeekTag() => data[_position];

    public int ReadInteger() => ReadValue().Aggregate(0, static (total, part) => (total << 8) | part);

    public byte[] ReadValue()
    {
        _position++;
        var length = (int)data[_position++];
        if ((length & 0x80) != 0)
        {
            var count = length & 0x7f;
            length = 0;
            for (var index = 0; index < count; index++)
            {
                length = (length << 8) | data[_position++];
            }
        }

        var value = data[_position..(_position + length)];
        _position += length;
        return value;
    }
}

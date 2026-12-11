using System.Buffers;
using System.Text;

namespace WoodRun.Proxy.Streams.Tls;

internal static class ClientHelloParser
{
    private const byte HandshakeRecord = 0x16;
    private const byte ClientHelloMessage = 0x01;
    private const int RecordHeaderLength = 5;
    private const int RandomLength = 32;
    private const ushort ServerNameExtension = 0;
    private const byte HostNameType = 0;

    public static ClientHelloStatus TryRead(ReadOnlySequence<byte> buffer, out string? serverName)
    {
        serverName = null;
        var reader = new SequenceReader<byte>(buffer);
        if (!reader.TryRead(out var contentType))
        {
            return ClientHelloStatus.Incomplete;
        }

        if (contentType != HandshakeRecord)
        {
            return ClientHelloStatus.NotTls;
        }

        if (!Skip(ref reader, 2) || !reader.TryReadBigEndian(out short recordLength))
        {
            return ClientHelloStatus.Incomplete;
        }

        if (buffer.Length < RecordHeaderLength + (ushort)recordLength)
        {
            return ClientHelloStatus.Incomplete;
        }

        var record = new SequenceReader<byte>(buffer.Slice(RecordHeaderLength, (ushort)recordLength));
        return ReadHandshake(ref record, out serverName) ? ClientHelloStatus.Complete : ClientHelloStatus.NotTls;
    }

    private static bool ReadHandshake(ref SequenceReader<byte> reader, out string? serverName)
    {
        serverName = null;
        if (!reader.TryRead(out var messageType) || messageType != ClientHelloMessage || !Skip(ref reader, 3 + 2 + RandomLength))
        {
            return false;
        }

        if (!SkipVector(ref reader, 1) || !SkipVector(ref reader, 2) || !SkipVector(ref reader, 1))
        {
            return false;
        }

        if (!reader.TryReadBigEndian(out short extensionsLength))
        {
            return true;
        }

        var end = reader.Consumed + (ushort)extensionsLength;
        while (reader.Consumed < end && reader.TryReadBigEndian(out short type) && reader.TryReadBigEndian(out short length))
        {
            if ((ushort)type == ServerNameExtension)
            {
                serverName = ReadServerName(reader.UnreadSequence.Slice(0, Math.Min((ushort)length, reader.Remaining)));
                return true;
            }

            if (!Skip(ref reader, (ushort)length))
            {
                return false;
            }
        }

        return true;
    }

    private static string? ReadServerName(ReadOnlySequence<byte> extension)
    {
        var reader = new SequenceReader<byte>(extension);
        if (!Skip(ref reader, 2) || !reader.TryRead(out var nameType) || nameType != HostNameType || !reader.TryReadBigEndian(out short nameLength))
        {
            return null;
        }

        return reader.Remaining >= (ushort)nameLength ? Encoding.ASCII.GetString(reader.UnreadSequence.Slice(0, (ushort)nameLength)) : null;
    }

    private static bool Skip(ref SequenceReader<byte> reader, long count)
    {
        if (reader.Remaining < count)
        {
            return false;
        }

        reader.Advance(count);
        return true;
    }

    private static bool SkipVector(ref SequenceReader<byte> reader, int lengthBytes)
    {
        int length;
        if (lengthBytes == 1)
        {
            if (!reader.TryRead(out var shortLength))
            {
                return false;
            }

            length = shortLength;
        }
        else
        {
            if (!reader.TryReadBigEndian(out short longLength))
            {
                return false;
            }

            length = (ushort)longLength;
        }

        return Skip(ref reader, length);
    }
}

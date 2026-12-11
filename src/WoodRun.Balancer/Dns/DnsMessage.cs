using System.Buffers.Binary;
using System.Net;
using System.Text;

namespace WoodRun.Balancer.Dns;

internal static class DnsMessage
{
    private const int HeaderLength = 12;
    private const ushort RecursionDesired = 0x0100;
    private const ushort TruncatedFlag = 0x0200;
    private const ushort ClassInternet = 1;
    private const byte PointerMask = 0xC0;

    public static byte[] Query(ushort id, string name, DnsRecordType type)
    {
        var buffer = new List<byte>(HeaderLength + name.Length + 6);
        Append16(buffer, id);
        Append16(buffer, RecursionDesired);
        Append16(buffer, 1);
        Append16(buffer, 0);
        Append16(buffer, 0);
        Append16(buffer, 0);
        foreach (var label in name.TrimEnd('.').Split('.'))
        {
            var bytes = Encoding.ASCII.GetBytes(label);
            buffer.Add((byte)bytes.Length);
            buffer.AddRange(bytes);
        }

        buffer.Add(0);
        Append16(buffer, (ushort)type);
        Append16(buffer, ClassInternet);
        return [.. buffer];
    }

    public static DnsResponse? Parse(ReadOnlySpan<byte> message)
    {
        try
        {
            return ParseUnchecked(message);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private static DnsResponse? ParseUnchecked(ReadOnlySpan<byte> message)
    {
        if (message.Length < HeaderLength)
        {
            return null;
        }

        var id = BinaryPrimitives.ReadUInt16BigEndian(message);
        var flags = BinaryPrimitives.ReadUInt16BigEndian(message[2..]);
        var questions = BinaryPrimitives.ReadUInt16BigEndian(message[4..]);
        var answers = BinaryPrimitives.ReadUInt16BigEndian(message[6..]);
        var offset = HeaderLength;
        for (var question = 0; question < questions; question++)
        {
            offset = SkipName(message, offset) + 4;
        }

        var records = new List<DnsRecord>(answers);
        for (var answer = 0; answer < answers && offset < message.Length; answer++)
        {
            var record = ReadRecord(message, ref offset);
            if (record is not null)
            {
                records.Add(record);
            }
        }

        return new DnsResponse(id, (flags & TruncatedFlag) != 0, flags & 0x000F, records);
    }

    private static DnsRecord? ReadRecord(ReadOnlySpan<byte> message, ref int offset)
    {
        var name = ReadName(message, offset);
        offset = SkipName(message, offset);
        var type = (DnsRecordType)BinaryPrimitives.ReadUInt16BigEndian(message[offset..]);
        var ttl = (int)Math.Min(BinaryPrimitives.ReadUInt32BigEndian(message[(offset + 4)..]), int.MaxValue);
        var length = BinaryPrimitives.ReadUInt16BigEndian(message[(offset + 8)..]);
        var data = offset + 10;
        offset = data + length;
        return type switch
        {
            DnsRecordType.A when length == 4 => new DnsRecord { Name = name, Type = type, Ttl = ttl, Address = new IPAddress(message.Slice(data, 4)).ToString() },
            DnsRecordType.Aaaa when length == 16 => new DnsRecord { Name = name, Type = type, Ttl = ttl, Address = new IPAddress(message.Slice(data, 16)).ToString() },
            DnsRecordType.Cname => new DnsRecord { Name = name, Type = type, Ttl = ttl, Target = ReadName(message, data) },
            DnsRecordType.Srv => new DnsRecord
            {
                Name = name,
                Type = type,
                Ttl = ttl,
                Priority = BinaryPrimitives.ReadUInt16BigEndian(message[data..]),
                Weight = BinaryPrimitives.ReadUInt16BigEndian(message[(data + 2)..]),
                Port = BinaryPrimitives.ReadUInt16BigEndian(message[(data + 4)..]),
                Target = ReadName(message, data + 6),
            },
            _ => null,
        };
    }

    private static string ReadName(ReadOnlySpan<byte> message, int offset)
    {
        var labels = new List<string>();
        for (var jumps = 0; offset < message.Length && jumps < 64; jumps++)
        {
            var length = message[offset];
            if (length == 0)
            {
                break;
            }

            if ((length & PointerMask) == PointerMask)
            {
                offset = BinaryPrimitives.ReadUInt16BigEndian(message[offset..]) & 0x3FFF;
                continue;
            }

            labels.Add(Encoding.ASCII.GetString(message.Slice(offset + 1, length)));
            offset += length + 1;
        }

        return string.Join('.', labels).ToLowerInvariant();
    }

    private static int SkipName(ReadOnlySpan<byte> message, int offset)
    {
        while (offset < message.Length)
        {
            var length = message[offset];
            if (length == 0)
            {
                return offset + 1;
            }

            if ((length & PointerMask) == PointerMask)
            {
                return offset + 2;
            }

            offset += length + 1;
        }

        return offset;
    }

    private static void Append16(List<byte> buffer, ushort value)
    {
        buffer.Add((byte)(value >> 8));
        buffer.Add((byte)value);
    }
}

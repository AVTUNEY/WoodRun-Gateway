using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using WoodRun.Balancer.Dns;

namespace WoodRun.Balancer.Tests.Dns;

internal sealed class FakeDnsServer : IAsyncDisposable
{
    private readonly UdpClient _udp = new(new IPEndPoint(IPAddress.Loopback, 0));
    private readonly CancellationTokenSource _stopping = new();
    private readonly Task _loop;

    public FakeDnsServer() => _loop = ServeAsync();

    public ConcurrentDictionary<(string Name, DnsRecordType Type), List<DnsRecord>> Records { get; } = new();

    public ConcurrentDictionary<string, int> Queries { get; } = new();

    public IPEndPoint Endpoint => (IPEndPoint)_udp.Client.LocalEndPoint!;

    public void Add(DnsRecord record) => Records.GetOrAdd((record.Name, record.Type), static _ => []).Add(record);

    public async ValueTask DisposeAsync()
    {
        await _stopping.CancelAsync();
        _udp.Dispose();
        await _loop.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        _stopping.Dispose();
    }

    private async Task ServeAsync()
    {
        while (!_stopping.IsCancellationRequested)
        {
            var request = await _udp.ReceiveAsync(_stopping.Token);
            var reply = Answer(request.Buffer);
            await _udp.SendAsync(reply, request.RemoteEndPoint, _stopping.Token);
        }
    }

    private byte[] Answer(byte[] query)
    {
        var (name, type, questionEnd) = Question(query);
        Queries.AddOrUpdate($"{(int)type}:{name}", 1, static (_, count) => count + 1);
        var found = Records.TryGetValue((name, type), out var records) ? records : [];
        var cname = type != DnsRecordType.Cname && Records.TryGetValue((name, DnsRecordType.Cname), out var aliases) ? aliases : [];
        var answers = found.Count > 0 ? found : cname;
        var known = Records.Keys.Any(key => key.Name == name);
        var output = new List<byte>(query[..questionEnd])
        {
            [2] = 0x81,
            [3] = (byte)(known ? 0x80 : 0x83),
            [6] = 0,
            [7] = (byte)answers.Count
        };
        foreach (var record in answers)
        {
            output.AddRange(Encode(record));
        }

        return [.. output];
    }

    private static (string Name, DnsRecordType Type, int End) Question(byte[] query)
    {
        var labels = new List<string>();
        var offset = 12;
        while (query[offset] != 0)
        {
            labels.Add(Encoding.ASCII.GetString(query, offset + 1, query[offset]));
            offset += query[offset] + 1;
        }

        var type = (DnsRecordType)BinaryPrimitives.ReadUInt16BigEndian(query.AsSpan(offset + 1));
        return (string.Join('.', labels), type, offset + 5);
    }

    private static byte[] Encode(DnsRecord record)
    {
        var data = record.Type switch
        {
            DnsRecordType.A or DnsRecordType.Aaaa => IPAddress.Parse(record.Address!).GetAddressBytes(),
            DnsRecordType.Cname => Name(record.Target!),
            _ => [.. Short(record.Priority), .. Short(record.Weight), .. Short(record.Port), .. Name(record.Target!)],
        };
        return [.. Name(record.Name), .. Short((int)record.Type), .. Short(1), .. BitConverter.GetBytes(BinaryPrimitives.ReverseEndianness((uint)record.Ttl)), .. Short(data.Length), .. data];
    }

    private static byte[] Name(string name) =>
        [.. name.Split('.').SelectMany(static label => (byte[])[(byte)label.Length, .. Encoding.ASCII.GetBytes(label)]), 0];

    private static byte[] Short(int value) => [(byte)(value >> 8), (byte)value];
}

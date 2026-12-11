using System.Text;

namespace WoodRun.Plugins.Observability.Statsd;

internal sealed class StatsdLogger(string prefix, double udpPacketSize, bool useTcp, Action<int> packetSizeTooSmall)
{
    private const string Separator = "\n";

    private readonly List<string> _buffer = [];
    private int _bufferSize;

    public List<string> Sent { get; } = [];

    private bool IsBuffering => !useTcp && udpPacketSize > 0;

    public void Send(string stat, string delta, string kind, double? sampleRate, IReadOnlyList<KeyValuePair<string, string>>? tags = null, string? tagStyle = null)
    {
        var message = StatsdMessage.Create(prefix, stat, delta, kind, sampleRate, tags, tagStyle);
        if (!IsBuffering)
        {
            Sent.Add(message);
            return;
        }

        if (Buffer(message) is { } packet)
        {
            Sent.Add(packet);
        }
    }

    public void Close()
    {
        if (IsBuffering && _bufferSize > 0)
        {
            Sent.Add(string.Join(Separator, _buffer));
        }
    }

    private string? Buffer(string message)
    {
        var size = Encoding.UTF8.GetByteCount(message);
        var total = _bufferSize + size;
        if (total <= udpPacketSize)
        {
            _buffer.Add(message);
            _bufferSize = total + 1;
            return null;
        }

        var truncated = _bufferSize == 0;
        if (truncated)
        {
            packetSizeTooSmall(size);
        }

        var flushed = string.Join(Separator, _buffer);
        _buffer.Clear();
        _buffer.Add(message);
        _bufferSize = size;
        return truncated ? null : flushed;
    }
}

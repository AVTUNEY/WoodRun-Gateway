using System.Text;

namespace WoodRun.EchoUpstream;

public sealed class RawConnectionReader(Stream stream)
{
    private const int BufferSize = 65536;

    private readonly byte[] _buffer = new byte[BufferSize];
    private int _start;
    private int _end;

    public async Task<string?> ReadLineAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            var available = _buffer.AsSpan(_start, _end - _start);
            var lineEnd = available.IndexOf("\r\n"u8);
            if (lineEnd >= 0)
            {
                var line = Encoding.Latin1.GetString(available[..lineEnd]);
                _start += lineEnd + 2;
                return line;
            }

            if (!await FillAsync(cancellationToken))
            {
                return null;
            }
        }
    }

    public async Task<byte[]> ReadExactlyAsync(int count, CancellationToken cancellationToken)
    {
        var result = new byte[count];
        var copied = 0;
        while (copied < count)
        {
            if (_start == _end && !await FillAsync(cancellationToken))
            {
                throw new EndOfStreamException("Connection closed while reading the request body.");
            }

            var chunk = Math.Min(count - copied, _end - _start);
            _buffer.AsSpan(_start, chunk).CopyTo(result.AsSpan(copied));
            _start += chunk;
            copied += chunk;
        }

        return result;
    }

    private async Task<bool> FillAsync(CancellationToken cancellationToken)
    {
        if (_start > 0)
        {
            _buffer.AsSpan(_start, _end - _start).CopyTo(_buffer);
            _end -= _start;
            _start = 0;
        }

        if (_end == _buffer.Length)
        {
            throw new InvalidDataException("Request line or header exceeds the echo buffer.");
        }

        var read = await stream.ReadAsync(_buffer.AsMemory(_end), cancellationToken);
        _end += read;
        return read > 0;
    }
}

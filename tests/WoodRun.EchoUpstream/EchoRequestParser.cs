using System.Globalization;

namespace WoodRun.EchoUpstream;

public static class EchoRequestParser
{
    private const int MaxHeaders = 256;

    public static async Task<EchoRequest?> ReadAsync(RawConnectionReader reader, CancellationToken cancellationToken)
    {
        var requestLine = await reader.ReadLineAsync(cancellationToken);
        if (string.IsNullOrEmpty(requestLine))
        {
            return null;
        }

        var parts = requestLine.Split(' ');
        if (parts.Length != 3)
        {
            throw new InvalidDataException($"Malformed request line: {requestLine}");
        }

        var headers = await ReadHeadersAsync(reader, cancellationToken);
        var chunked = IsChunked(headers);
        var body = chunked
            ? await ReadChunkedBodyAsync(reader, cancellationToken)
            : await reader.ReadExactlyAsync(ContentLength(headers), cancellationToken);

        return new EchoRequest(parts[0], parts[1], parts[2], headers, body, chunked);
    }

    private static async Task<List<KeyValuePair<string, string>>> ReadHeadersAsync(
        RawConnectionReader reader,
        CancellationToken cancellationToken)
    {
        var headers = new List<KeyValuePair<string, string>>();
        while (true)
        {
            var line = await reader.ReadLineAsync(cancellationToken)
                ?? throw new EndOfStreamException("Connection closed inside the header block.");
            if (line.Length == 0)
            {
                return headers;
            }

            if (headers.Count == MaxHeaders)
            {
                throw new InvalidDataException("Too many request headers.");
            }

            var colon = line.IndexOf(':');
            if (colon <= 0)
            {
                throw new InvalidDataException($"Malformed header line: {line}");
            }

            headers.Add(new(line[..colon], line[(colon + 1)..].Trim(' ', '\t')));
        }
    }

    private static bool IsChunked(List<KeyValuePair<string, string>> headers) =>
        headers.Exists(static header =>
            header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase)
            && header.Value.Contains("chunked", StringComparison.OrdinalIgnoreCase));

    private static int ContentLength(List<KeyValuePair<string, string>> headers)
    {
        var header = headers.Find(static header =>
            header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase));
        return header.Value is null ? 0 : int.Parse(header.Value, CultureInfo.InvariantCulture);
    }

    private static async Task<byte[]> ReadChunkedBodyAsync(RawConnectionReader reader, CancellationToken cancellationToken)
    {
        using var body = new MemoryStream();
        while (true)
        {
            var sizeLine = await reader.ReadLineAsync(cancellationToken)
                ?? throw new EndOfStreamException("Connection closed inside a chunked body.");
            var size = int.Parse(sizeLine.Split(';')[0].Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (size == 0)
            {
                await SkipTrailersAsync(reader, cancellationToken);
                return body.ToArray();
            }

            body.Write(await reader.ReadExactlyAsync(size, cancellationToken));
            await reader.ReadLineAsync(cancellationToken);
        }
    }

    private static async Task SkipTrailersAsync(RawConnectionReader reader, CancellationToken cancellationToken)
    {
        while (!string.IsNullOrEmpty(await reader.ReadLineAsync(cancellationToken)))
        {
        }
    }
}

using System.Buffers.Binary;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Core.Lua;

namespace WoodRun.Llm.Streaming;

public static class AwsEventStreamReader
{
    private const int MinimumChunk = 16;
    private const int PreludeLength = 12;
    private const int ChecksumLength = 4;
    private const byte TrueType = 0;
    private const byte FalseType = 1;
    private const byte StringType = 7;

    public static List<SseEvent> Read(ReadOnlySpan<byte> chunk)
    {
        var events = new List<SseEvent>();
        if (chunk.Length < MinimumChunk)
        {
            return events;
        }

        while (chunk.Length >= PreludeLength + ChecksumLength)
        {
            var messageLength = (int)BinaryPrimitives.ReadUInt32BigEndian(chunk);
            var headersLength = (int)BinaryPrimitives.ReadUInt32BigEndian(chunk[4..]);
            if (messageLength > chunk.Length || PreludeLength + headersLength + ChecksumLength > messageLength)
            {
                break;
            }

            var headers = ReadHeaders(chunk.Slice(PreludeLength, headersLength));
            if (headers is null)
            {
                break;
            }

            var body = chunk[(PreludeLength + headersLength)..(messageLength - ChecksumLength)];
            var message = new JsonObject { ["headers"] = headers, ["body"] = Encoding.UTF8.GetString(body) };
            events.Add(new SseEvent(Data: CjsonText.Encode(message)));
            chunk = chunk[messageLength..];
        }

        return events;
    }

    private static JsonObject? ReadHeaders(ReadOnlySpan<byte> headers)
    {
        var result = new JsonObject();
        while (headers.Length > 0)
        {
            var keyLength = headers[0];
            if (headers.Length < keyLength + 2)
            {
                return null;
            }

            var key = Encoding.UTF8.GetString(headers.Slice(1, keyLength));
            var type = headers[keyLength + 1];
            headers = headers[(keyLength + 2)..];
            var (value, consumed) = ReadValue(type, headers);
            if (consumed < 0)
            {
                return null;
            }

            result[key] = value;
            headers = headers[consumed..];
        }

        return result;
    }

    private static (JsonNode? Value, int Consumed) ReadValue(byte type, ReadOnlySpan<byte> headers)
    {
        switch (type)
        {
            case TrueType:
                return (true, 0);
            case FalseType:
                return (false, 0);
            case StringType when headers.Length >= 2:
                var length = BinaryPrimitives.ReadUInt16BigEndian(headers);
                return headers.Length < length + 2 ? (null, -1) : (Encoding.UTF8.GetString(headers.Slice(2, length)), length + 2);
            default:
                return (null, -1);
        }
    }
}

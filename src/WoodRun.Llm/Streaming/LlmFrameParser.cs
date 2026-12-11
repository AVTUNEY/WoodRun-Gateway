using System.Text;

namespace WoodRun.Llm.Streaming;

public sealed class LlmFrameParser
{
    private static readonly char[] _lineBreaks = ['\r', '\n'];
    private static readonly char[] _luaSpaces = [' ', '\t', '\n', '\v', '\f', '\r'];

    private readonly Decoder _decoder = Encoding.UTF8.GetDecoder();

    public string? TruncatedFrame { get; set; }

    public JsonArrayIteratorState? JsonArrayState { get; set; }

    public LlmResult<List<SseEvent>?> Parse(ReadOnlySpan<byte> frame, string? contentType)
    {
        if (frame.IsEmpty)
        {
            return LlmResults.Ok<List<SseEvent>?>(null);
        }

        if (contentType == LlmStreamContentTypes.AwsEventStream)
        {
            return LlmResults.Ok<List<SseEvent>?>(AwsEventStreamReader.Read(frame));
        }

        var text = Decode(frame);
        if (contentType == LlmStreamContentTypes.GeminiStream)
        {
            return ParseJsonArray(text);
        }

        if (JsonArrayState is null && TruncatedFrame is null && text.TrimStart(_luaSpaces).StartsWith('{'))
        {
            return LlmResults.Ok<List<SseEvent>?>(ParseJsonLines(text));
        }

        return LlmResults.Ok<List<SseEvent>?>(ParseServerSentEvents(text));
    }

    private string Decode(ReadOnlySpan<byte> frame)
    {
        var characters = new char[_decoder.GetCharCount(frame, flush: false)];
        var written = _decoder.GetChars(frame, characters, flush: false);
        return new string(characters, 0, written);
    }

    private LlmResult<List<SseEvent>?> ParseJsonArray(string text)
    {
        var created = JsonArrayIterator.Create(text, JsonArrayState);
        if (!created.IsSuccess)
        {
            return LlmResults.Fail<List<SseEvent>?>(created.Error!);
        }

        var iterator = created.Value!;
        var events = new List<SseEvent>();
        while (iterator.Next() is { } element)
        {
            JsonArrayState = iterator.State;
            events.Add(new SseEvent(Data: element));
            if (iterator.State.Eof)
            {
                JsonArrayState = null;
                events.Add(new SseEvent(Data: LlmStreamContentTypes.SseTerminator));
                break;
            }
        }

        return LlmResults.Ok<List<SseEvent>?>(events);
    }

    private static List<SseEvent> ParseJsonLines(string text)
    {
        var events = new List<SseEvent>();
        foreach (var line in text.Split(_lineBreaks, StringSplitOptions.RemoveEmptyEntries))
        {
            events.Add(new SseEvent(Data: line));
        }

        return events;
    }

    private List<SseEvent> ParseServerSentEvents(string text)
    {
        var events = new List<SseEvent>();
        var lines = text.Split('\n');
        var current = new SseEvent();
        for (var index = 0; index < lines.Length; index++)
        {
            var line = lines[index];
            if (line.Length == 0)
            {
                events.Add(current);
                current = new SseEvent();
            }

            if (line.Length > 0 && index == lines.Length - 1)
            {
                TruncatedFrame = string.Concat(TruncatedFrame, line);
                break;
            }

            if (TruncatedFrame is not null)
            {
                line = string.Concat(TruncatedFrame, line);
                TruncatedFrame = null;
            }

            current = ApplyField(current, line);
        }

        return events;
    }

    private static SseEvent ApplyField(SseEvent current, string line)
    {
        var colon = line.IndexOf(':', StringComparison.Ordinal);
        if (colon <= 0)
        {
            return current;
        }

        var value = line[(colon + 1)..].TrimStart(_luaSpaces);
        return line[..colon] switch
        {
            "event" => current with { Event = value },
            "id" => current with { Id = value },
            "data" => current with { Data = value },
            _ => current,
        };
    }
}

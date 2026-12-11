namespace WoodRun.Llm.Streaming;

public static class LlmStreamContentTypes
{
    public const string SseTerminator = "[DONE]";
    public const string EventStream = "text/event-stream";
    public const string AwsEventStream = "application/vnd.amazon.eventstream";
    public const string GeminiStream = "application/json";

    private static readonly HashSet<string> _supported =
        [EventStream, AwsEventStream, GeminiStream, "application/stream+json", "application/x-ndjson"];

    public static bool IsSupported(string mediaType) => _supported.Contains(mediaType);

    public static string MediaType(string contentType)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        var separator = contentType.IndexOf(';', StringComparison.Ordinal);
        return separator < 0 ? contentType : contentType[..separator];
    }
}

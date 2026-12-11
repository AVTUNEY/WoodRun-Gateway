using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class BedrockStreamTests
{
    private static readonly LlmModelConfig _model = new() { Name = "aws-titan-v1:0", Provider = LlmProviders.Bedrock };

    [Fact(DisplayName = "bedrock: the Converse event stream becomes OpenAI tool call chunks and token usage")]
    public void Converts_the_event_stream()
    {
        var frames = Chunks().SelectMany(static chunk => new LlmFrameParser().Parse(chunk, LlmStreamContentTypes.AwsEventStream).Value!)
            .Select(static streamEvent => TestDrivers.Bedrock.FromStreamEvent(streamEvent, _model, LlmRouteTypes.Chat))
            .ToList();

        var chunks = frames.Where(static frame => frame.Formatted is { Length: > 0 } text && text != "[DONE]").Select(static frame => JsonNode.Parse(frame.Formatted!)!).ToList();
        var calls = chunks.Select(static chunk => chunk["choices"]![0]!["delta"]!["tool_calls"]?[0]?["function"]).Where(static function => function is not null).ToList();
        Assert.Equal("assistant", chunks[0]["choices"]![0]!["delta"]!["role"]!.GetValue<string>());
        Assert.Equal("add", calls.First(static function => function!["name"] is not null)!["name"]!.GetValue<string>());
        JsonAssert.Same("""{"a":2,"b":12}""", string.Concat(calls.Select(static function => function!["arguments"]?.GetValue<string>())));
        Assert.Equal("tool_calls", chunks[^1]["choices"]![0]!["finish_reason"]!.GetValue<string>());
        Assert.Equal("[DONE]", frames[^1].Formatted);
        Assert.NotNull(frames[^1].Usage);
    }

    [Fact(DisplayName = "bedrock: events without data, type or body become empty frames")]
    public void Handles_empty_events()
    {
        Assert.Equal("", Convert(null).Formatted);
        Assert.Equal("", Convert("""{"headers":{},"body":"{}"}""").Formatted);
        Assert.Equal("", Convert("""{"headers":{":event-type":"messageStart"},"body":"nope"}""").Formatted);
        Assert.Null(Convert("""{"headers":{":event-type":"contentBlockStop"},"body":"{}"}""").Formatted);
    }

    [Fact(DisplayName = "bedrock: metadata events end the stream with usage")]
    public void Reports_usage()
    {
        var frame = Convert("""{"headers":{":event-type":"metadata"},"body":"{\"usage\":{\"inputTokens\":12,\"outputTokens\":30}}"}""");

        Assert.Equal("[DONE]", frame.Formatted);
        Assert.Equal((12d, 30d), (frame.Usage!.PromptTokens, frame.Usage.CompletionTokens));
        Assert.False(TestDrivers.Bedrock.StreamTokenCountsAreTotals);
    }

    private static LlmStreamFrame Convert(string? data) => TestDrivers.Bedrock.FromStreamEvent(new SseEvent(Data: data), _model, LlmRouteTypes.Chat);

    private static IEnumerable<byte[]> Chunks() =>
        Enumerable.Range(1, 3).Select(static index => Convert64(Fixtures.Text($"bedrock/chunks/chunk-{index}.txt")));

    private static byte[] Convert64(string text) => System.Convert.FromBase64String(text.Trim());
}

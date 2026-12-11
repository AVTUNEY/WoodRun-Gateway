using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Streaming;

public sealed class LlmFrameParserTests
{
    private const string Formats = "unit/streaming-chunk-formats/";

    [Theory(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms Gemini type (split into parts)")]
    [InlineData("partial-json-split", 2)]
    [InlineData("partial-json-split-three-parts", 3)]
    public void Joins_split_json_arrays(string folder, int parts)
    {
        var parser = new LlmFrameParser();
        var result = new StringBuilder();
        for (var part = 1; part <= parts; part++)
        {
            var events = parser.Parse(Fixtures.Bytes($"{Formats}{folder}/input-{part}.bin"), "application/json");
            foreach (var streamEvent in events.Value!)
            {
                result.Append(JsonNode.Parse(streamEvent.Data!)!["candidates"]![0]!["content"]!["parts"]![0]!["text"]!.GetValue<string>());
            }
        }

        Assert.Equal(Fixtures.Text($"{Formats}{folder}/expected-output.bin"), result.ToString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms Gemini type (beginning of stream)")]
    public void Parses_the_beginning_of_a_json_array_stream()
    {
        var events = new LlmFrameParser().Parse(Fixtures.Bytes($"{Formats}partial-json-beginning/input.bin"), "application/json");

        AssertEvents(Fixtures.Text($"{Formats}partial-json-beginning/expected-output.json"), events.Value!);
    }

    [Fact(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms Gemini type (end of stream)")]
    public void Parses_the_end_of_a_json_array_stream()
    {
        var parser = new LlmFrameParser { JsonArrayState = new JsonArrayIteratorState { Started = true } };

        var events = parser.Parse(Fixtures.Bytes($"{Formats}partial-json-end/input.bin"), "application/json");

        AssertEvents(Fixtures.Text($"{Formats}partial-json-end/expected-output.json"), events.Value!);
    }

    [Theory(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms complete-json and text/event-stream types")]
    [InlineData("complete-json")]
    [InlineData("text-event-stream")]
    public void Parses_event_streams(string folder)
    {
        var events = new LlmFrameParser().Parse(Fixtures.Bytes($"{Formats}{folder}/input.bin"), "text/event-stream");

        AssertEvents(Fixtures.Text($"{Formats}{folder}/expected-output.json"), events.Value!);
    }

    [Fact(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms application/vnd.amazon.eventstream (AWS) type")]
    public void Parses_aws_event_streams()
    {
        var events = new LlmFrameParser().Parse(Fixtures.Bytes($"{Formats}aws/input.bin"), "application/vnd.amazon.eventstream").Value!;
        var expected = JsonNode.Parse(Fixtures.Text($"{Formats}aws/expected-output.json"))!.AsArray();

        Assert.Equal(expected.Count, events.Count);
        for (var index = 0; index < expected.Count; index++)
        {
            JsonAssert.Same(expected[index]!["data"]!.GetValue<string>(), events[index].Data!);
        }
    }

    [Fact(DisplayName = "ai-proxy: (unit) a truncated server-sent event is completed by the next frame")]
    public void Completes_truncated_events()
    {
        var parser = new LlmFrameParser();

        var first = parser.Parse("data: {\"a\":1}\n\ndata: {\"b\""u8, "text/event-stream").Value!;
        var second = parser.Parse(":2}\n\n"u8, "text/event-stream").Value!;

        Assert.Equal(["{\"a\":1}"], first.Select(static item => item.Data));
        Assert.Equal(["{\"b\":2}", null], second.Select(static item => item.Data));
    }

    private static void AssertEvents(string expected, List<SseEvent> actual)
    {
        var array = new JsonArray([.. actual.Select(static item => (JsonNode)new JsonObject { ["data"] = item.Data })]);
        JsonAssert.Same(JsonNode.Parse(expected), array);
    }
}

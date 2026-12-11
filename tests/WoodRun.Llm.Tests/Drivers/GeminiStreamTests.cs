using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class GeminiStreamTests
{
    private static readonly LlmModelConfig _model = new() { Name = "gemini-1.5-flash", Provider = LlmProviders.Gemini };

    [Fact(DisplayName = "gemini: a text stream element becomes an OpenAI chunk with running token totals")]
    public void Converts_text_elements()
    {
        var frame = Convert("""{"candidates":[{"content":{"role":"model","parts":[{"text":"Hello"}]},"finishReason":"STOP"}],"usageMetadata":{"promptTokenCount":4,"candidatesTokenCount":2}}""");

        JsonAssert.Same("""{"model":"gemini-1.5-flash","choices":[{"delta":{"content":"Hello","role":"assistant"},"index":0,"finish_reason":"STOP"}]}""", frame.Formatted!);
        Assert.Equal((4d, 2d), (frame.Usage!.PromptTokens, frame.Usage.CompletionTokens));
        Assert.True(TestDrivers.Gemini.StreamTokenCountsAreTotals);
    }

    [Fact(DisplayName = "gemini: a function call stream element becomes OpenAI tool call deltas")]
    public void Converts_function_calls()
    {
        var frame = Convert("""{"candidates":[{"content":{"role":"model","parts":[{"functionCall":{"name":"add","args":{"a":2,"b":12}}}]}}]}""");

        var call = JsonNode.Parse(frame.Formatted!)!["choices"]![0]!["delta"]!["tool_calls"]![0]!;
        Assert.Equal("add", call["function"]!["name"]!.GetValue<string>());
        JsonAssert.Same("""{"a":2,"b":12}""", call["function"]!["arguments"]!.GetValue<string>());
        Assert.Equal("function", call["type"]!.GetValue<string>());
        Assert.Equal((0d, 0d), (frame.Usage!.PromptTokens, frame.Usage.CompletionTokens));
    }

    [Fact(DisplayName = "gemini: the end of the JSON array, empty and broken elements")]
    public void Handles_terminator_and_noise()
    {
        Assert.Equal("[DONE]", Convert("[DONE]").Formatted);
        Assert.Null(Convert("").Formatted);
        Assert.Equal("failed to decode stream event frame from gemini", Convert("{broken").Error);
        Assert.Null(Convert("""{"candidates":[]}""").Formatted);
    }

    [Fact(DisplayName = "ai-proxy: (unit) streaming transformer tests transforms Gemini type into OpenAI chunks")]
    public void Converts_parsed_gemini_frames()
    {
        var parser = new LlmFrameParser();
        var events = parser.Parse("[{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"Hi\"}]}}]},"u8, LlmStreamContentTypes.GeminiStream).Value!;
        events.AddRange(parser.Parse("{\"candidates\":[{\"content\":{\"parts\":[{\"text\":\"!\"}]}}]}]"u8, LlmStreamContentTypes.GeminiStream).Value!);

        var formatted = events.Select(streamEvent => TestDrivers.Gemini.FromStreamEvent(streamEvent, _model, LlmRouteTypes.Chat).Formatted).ToList();

        Assert.Equal(["Hi", "!"], formatted.Take(2).Select(static text => JsonNode.Parse(text!)!["choices"]![0]!["delta"]!["content"]!.GetValue<string>()));
        Assert.Equal("[DONE]", formatted[^1]);
    }

    private static Llm.Drivers.LlmStreamFrame Convert(string data) =>
        TestDrivers.Gemini.FromStreamEvent(new SseEvent(Data: data), _model, LlmRouteTypes.Chat);
}

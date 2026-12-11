using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Cohere;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class CohereStreamTests
{
    private const string StreamEnd = """{"is_finished":true,"event_type":"stream-end","response":{"generation_id":"g","meta":{"billed_units":{"input_tokens":57,"output_tokens":123}}},"finish_reason":"COMPLETE"}""";

    private static readonly CohereDriver _driver = new(TestDrivers.Services);
    private static readonly LlmModelConfig _model = new() { Name = "command", Provider = LlmProviders.Cohere };

    [Fact(DisplayName = "cohere: stream-start opens the stream and later tokens carry its id")]
    public void Carries_the_generation_id()
    {
        var state = new LlmStreamState();

        var start = _driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"stream-start","generation_id":"3f41"}"""), _model, LlmRouteTypes.Chat, state);
        var token = _driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"text-generation","text":"1"}"""), _model, LlmRouteTypes.Chat, state);
        var completion = _driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"text-generation","text":"1"}"""), _model, LlmRouteTypes.Completions, state);

        JsonAssert.Same("""{"choices":[{"delta":{"content":"","role":"assistant"},"index":0}],"id":"3f41","model":"command","object":"chat.completion.chunk"}""", start.Formatted!);
        JsonAssert.Same("""{"choices":[{"delta":{"content":"1"},"index":0,"finish_reason":null,"logprobs":null}],"id":"3f41","model":"command","object":"chat.completion.chunk"}""", token.Formatted!);
        JsonAssert.Same("""{"choices":[{"text":"1","index":0,"finish_reason":null,"logprobs":null}],"id":"3f41","model":"command","object":"text_completion"}""", completion.Formatted!);
    }

    [Fact(DisplayName = "cohere: stream-end ends the stream with billed token counts")]
    public void Ends_with_usage()
    {
        var end = _driver.FromStreamEvent(new SseEvent(Data: StreamEnd), _model, LlmRouteTypes.Chat);

        Assert.Equal(new LlmStreamFrame("[DONE]", null, new LlmTokenUsage(57, 123)), end);
    }

    [Theory(DisplayName = "cohere: stream-end token count fallbacks")]
    [InlineData("""{"event_type":"stream-end"}""", 0, 0)]
    [InlineData("""{"event_type":"stream-end","response":{"token_count":{"response_tokens":5,"prompt_tokens":7}},"token_count":{"prompt_tokens":3}}""", 3, 5)]
    public void Falls_back_to_token_counts(string data, double prompt, double completion)
    {
        var end = _driver.FromStreamEvent(new SseEvent(Data: data), _model, LlmRouteTypes.Chat);

        Assert.Equal(new LlmTokenUsage(prompt, completion), end.Usage);
    }

    [Fact(DisplayName = "cohere: stream-end with response token counts but no event token counts fails")]
    public void Fails_on_the_event_token_count_lookup()
    {
        var end = _driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"stream-end","response":{"token_count":{"response_tokens":5}}}"""), _model, LlmRouteTypes.Chat);

        Assert.Equal(new LlmStreamFrame(null, "transformation failed from type cohere://stream/llm/v1/chat: attempt to index field 'token_count' (a nil value)"), end);
    }

    [Fact(DisplayName = "cohere: empty, unknown and malformed stream frames")]
    public void Ignores_other_frames()
    {
        Assert.Equal(new LlmStreamFrame(null), _driver.FromStreamEvent(new SseEvent(Data: ""), _model, LlmRouteTypes.Chat));
        Assert.Equal(new LlmStreamFrame(null), _driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"search-results"}"""), _model, LlmRouteTypes.Chat));
        Assert.StartsWith("transformation failed from type cohere://stream/llm/v1/chat: failed to decode event frame from cohere: ", _driver.FromStreamEvent(new SseEvent(Data: "{"), _model, LlmRouteTypes.Chat).Error);
        Assert.Null(JsonNode.Parse(_driver.FromStreamEvent(new SseEvent(Data: """{"event_type":"text-generation"}"""), _model, LlmRouteTypes.Chat).Formatted!)!["id"]);
    }
}

using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Cohere;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class CohereFormatTests
{
    private static readonly CohereDriver _driver = new(TestDrivers.Services);

    public static TheoryData<string> Formats => [LlmRouteTypes.Chat, LlmRouteTypes.Completions];

    public static TheoryData<string, string> StreamFormats => new()
    {
        { LlmRouteTypes.Chat, "command" },
        { LlmRouteTypes.Completions, "command-light" },
    };

    [Theory(DisplayName = "ai-proxy: (unit) cohere format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_to_the_provider_request(string routeType)
    {
        var request = Fixtures.Json($"unit/requests/{FileName(routeType)}.json");

        var converted = _driver.ToFormat(request, Model(routeType), routeType);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/cohere/{FileName(routeType)}.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) cohere format test converts from provider response format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_from_the_provider_response(string routeType)
    {
        var response = Fixtures.Text($"unit/real-responses/cohere/{FileName(routeType)}.json");

        var converted = _driver.FromFormat(response, Model(routeType), routeType);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/cohere/{FileName(routeType)}.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Theory(DisplayName = "ai-proxy: (unit) cohere stream format test converts to provider request format correctly")]
    [MemberData(nameof(StreamFormats))]
    public void Converts_stream_frames(string routeType, string modelName)
    {
        var frame = Fixtures.Bytes($"unit/real-stream-frames/cohere/{FileName(routeType)}.txt");

        var events = new LlmFrameParser().Parse(frame, null);
        var converted = _driver.FromStreamEvent(events.Value![0], new LlmModelConfig { Name = modelName, Provider = LlmProviders.Cohere }, routeType);

        Assert.Null(converted.Error);
        var expected = routeType == LlmRouteTypes.Chat
            ? """[{"delta":{"content":"the answer"},"finish_reason":null,"index":0,"logprobs":null}]"""
            : """[{"text":"the answer","finish_reason":null,"index":0,"logprobs":null}]""";
        JsonAssert.Same(JsonNode.Parse(expected), JsonNode.Parse(converted.Formatted!)!["choices"]);
    }

    [Fact(DisplayName = "cohere: requests with tools are sent in OpenAI format")]
    public void Sends_tools_in_openai_format()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"tools":[{"type":"function","function":{"name":"f"}}],"top_k":3}""")!.AsObject();

        var converted = _driver.ToFormat(request, Model(LlmRouteTypes.Chat), LlmRouteTypes.Chat);

        var body = converted.Value!.Body;
        Assert.Equal("hi", body["messages"]![0]!["content"]!.GetValue<string>());
        Assert.Equal("command", body["model"]!.GetValue<string>());
        Assert.False(body["stream"]!.GetValue<bool>());
        Assert.False(body.ContainsKey("top_k"));
    }

    [Fact(DisplayName = "cohere: a single message has no chat history and the request object is reused")]
    public void Converts_a_single_message()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"stream":true,"apikey":"x"}""")!.AsObject();

        var converted = _driver.ToFormat(request, new LlmModelConfig { Name = "command", Provider = LlmProviders.Cohere }, LlmRouteTypes.Chat);

        Assert.Same(request, converted.Value!.Body);
        JsonAssert.Same("""{"message":"hi","stream":true,"apikey":"x","model":"command"}""", request.ToJsonString());
    }

    [Fact(DisplayName = "cohere: transformation errors")]
    public void Reports_transformation_errors()
    {
        var model = Model(LlmRouteTypes.Chat);

        Assert.Equal("cannot run a 'prompt' and a history of 'messages' at the same time - refer to schema", _driver.ToFormat(JsonNode.Parse("""{"prompt":"a","messages":[{"content":"b"}]}""")!.AsObject(), model, LlmRouteTypes.Chat).Error);
        Assert.Equal("error transforming to cohere://llm/v1/chat", _driver.ToFormat(JsonNode.Parse("""{"messages":"text"}""")!.AsObject(), model, LlmRouteTypes.Chat).Error);
        Assert.Equal("no transformer for cohere://llm/v1/embeddings", _driver.ToFormat(JsonNode.Parse("{}")!.AsObject(), model, "llm/v1/embeddings").Error);
    }

    [Fact(DisplayName = "cohere: chat responses of the generate, chat and v2 APIs")]
    public void Converts_chat_responses()
    {
        var model = Model(LlmRouteTypes.Chat);
        var generate = """{"id":"g1","prompt":"p","generations":[{"text":"a"},{"text":"b"}],"meta":{"billed_units":{"input_tokens":1,"output_tokens":2}}}""";
        var v2 = """{"id":"c2","finish_reason":"TOOL_CALL","message":{"tool_plan":"plan","content":[{"text":"x"}],"tool_calls":[{"id":"t"}]},"usage":{"billed_units":{"input_tokens":3,"output_tokens":4}}}""";

        JsonAssert.Same(
            """{"choices":[{"index":0,"text":"a","finish_reason":"stop"},{"index":1,"text":"b","finish_reason":"stop"}],"object":"text_completion","model":"command","id":"g1","usage":{"completion_tokens":2,"prompt_tokens":1,"total_tokens":3}}""",
            _driver.FromFormat(generate, model, LlmRouteTypes.Chat).Value!);
        JsonAssert.Same(
            """{"choices":[{"index":0,"message":{"role":"assistant","content":"plan","tool_calls":[{"id":"t"}]},"finish_reason":"TOOL_CALL"}],"object":"chat.completion","model":"command","id":"c2","usage":{"completion_tokens":4,"prompt_tokens":3,"total_tokens":7}}""",
            _driver.FromFormat(v2, model, LlmRouteTypes.Chat).Value!);
    }

    [Fact(DisplayName = "cohere: completions route reads chat token counts")]
    public void Converts_chat_text_on_the_completions_route()
    {
        var response = """{"text":"hi","generation_id":"g","token_count":{"prompt_tokens":1,"response_tokens":2,"total_tokens":3}}""";

        var converted = _driver.FromFormat(response, Model(LlmRouteTypes.Completions), LlmRouteTypes.Completions);

        JsonAssert.Same(
            """{"choices":[{"index":0,"message":{"role":"assistant","content":"hi"},"finish_reason":"stop"}],"object":"chat.completion","model":"command","id":"g","usage":{"completion_tokens":2,"prompt_tokens":1,"total_tokens":3}}""",
            converted.Value!);
    }

    [Fact(DisplayName = "cohere: response errors")]
    public void Reports_response_errors()
    {
        var chat = Model(LlmRouteTypes.Chat);

        Assert.Equal("transformation failed from type cohere://llm/v1/chat: 'text' or 'generations' missing from cohere response body", _driver.FromFormat("""{"nothing":1}""", chat, LlmRouteTypes.Chat).Error);
        Assert.Equal("transformation failed from type cohere://llm/v1/chat: failed to decode cohere response", _driver.FromFormat("<html>", chat, LlmRouteTypes.Chat).Error);
        Assert.Equal(
            "transformation failed from type cohere://llm/v1/chat: attempt to perform arithmetic on field 'output_tokens' (a nil value)",
            _driver.FromFormat("""{"text":"a","meta":{"billed_units":{"input_tokens":1}}}""", chat, LlmRouteTypes.Chat).Error);
        Assert.Equal(
            "transformation failed from type cohere://llm/v1/completions: attempt to index field 'billed_units' (a nil value)",
            _driver.FromFormat("""{"prompt":"p","generations":[],"meta":{}}""", chat, LlmRouteTypes.Completions).Error);
        Assert.Equal("no transformer available from format cohere://preserve", _driver.FromFormat("{}", chat, LlmRouteTypes.Preserve).Error);
    }

    internal static LlmModelConfig Model(string routeType) => new()
    {
        Name = "command",
        Provider = LlmProviders.Cohere,
        Options = routeType == LlmRouteTypes.Chat
            ? new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, TopP = 1.0 }
            : new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, TopP = 0.75, TopK = 5 },
    };

    private static string FileName(string routeType) => routeType.Replace('/', '-');
}

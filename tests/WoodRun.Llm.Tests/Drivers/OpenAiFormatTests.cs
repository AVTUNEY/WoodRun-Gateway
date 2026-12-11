using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class OpenAiFormatTests
{
    public static TheoryData<string, string> Formats => new()
    {
        { "llm/v1/chat", "gpt-4" },
        { "llm/v1/completions", "gpt-3.5-turbo-instruct" },
    };

    [Theory(DisplayName = "ai-proxy: (unit) openai format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_to_the_provider_request(string routeType, string modelName)
    {
        var request = Fixtures.Json($"unit/requests/{FileName(routeType)}.json");

        var converted = TestDrivers.OpenAi.ToFormat(request, Model(modelName), routeType);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/openai/{FileName(routeType)}.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) openai format test converts from provider response format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_from_the_provider_response(string routeType, string modelName)
    {
        var response = Fixtures.Text($"unit/real-responses/openai/{FileName(routeType)}.json");

        var converted = TestDrivers.OpenAi.FromFormat(response, Model(modelName), routeType);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/openai/{FileName(routeType)}.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Theory(DisplayName = "ai-proxy: (unit) openai stream format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_stream_frames(string routeType, string modelName)
    {
        var frame = Fixtures.Bytes($"unit/real-stream-frames/openai/{FileName(routeType)}.txt");

        var events = new LlmFrameParser().Parse(frame, null);
        var converted = TestDrivers.OpenAi.FromStreamEvent(events.Value![0], Model(modelName), routeType);

        Assert.Null(converted.Error);
        var expected = routeType == LlmRouteTypes.Chat
            ? """[{"delta":{"content":"the answer"},"finish_reason":null,"index":0,"logprobs":null}]"""
            : """[{"text":"the answer","finish_reason":null,"index":0,"logprobs":null}]""";
        JsonAssert.Same(JsonNode.Parse(expected), JsonNode.Parse(converted.Formatted!)!["choices"]);
    }

    [Fact(DisplayName = "ai-proxy: (unit) openai driver rejects an unknown route type")]
    public void Rejects_unknown_route_types()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        Assert.Equal("no transformer for openai://llm/v1/chatnopenotsupported", TestDrivers.OpenAi.ToFormat(request, Model("gpt-4"), "llm/v1/chatnopenotsupported").Error);
        Assert.Equal("no transformer available from format openai://llm/v1/chatnopenotsupported", TestDrivers.OpenAi.FromFormat("{}", Model("gpt-4"), "llm/v1/chatnopenotsupported").Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) openai driver reports a response without choices")]
    public void Reports_missing_choices()
    {
        Assert.Equal("transformation failed from type openai://llm/v1/chat: 'choices' not in llm/v1/chat response", TestDrivers.OpenAi.FromFormat("""{"nothing":1}""", Model("gpt-4"), LlmRouteTypes.Chat).Error);
        Assert.Equal("transformation failed from type openai://llm/v1/completions: failed to decode llm/v1/completions response", TestDrivers.OpenAi.FromFormat("not json", Model("gpt-4"), LlmRouteTypes.Completions).Error);
    }

    private static LlmModelConfig Model(string name) => new()
    {
        Name = name,
        Provider = LlmProviders.OpenAi,
        Options = new LlmModelOptions { MaxTokens = 512, Temperature = 0.5 },
    };

    private static string FileName(string routeType) => routeType.Replace('/', '-');
}

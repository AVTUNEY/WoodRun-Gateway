using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Llama2;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class Llama2FormatTests
{
    private static readonly Llama2Driver _driver = new(TestDrivers.Services);

    public static TheoryData<string, string> Formats => new()
    {
        { "raw", LlmRouteTypes.Chat },
        { "raw", LlmRouteTypes.Completions },
        { "ollama", LlmRouteTypes.Chat },
        { "ollama", LlmRouteTypes.Completions },
    };

    [Theory(DisplayName = "ai-proxy: (unit) llama2 format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_to_the_provider_request(string format, string routeType)
    {
        var request = Fixtures.Json($"unit/requests/{FileName(routeType)}.json");

        var converted = _driver.ToFormat(request, Model(format, routeType), routeType);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/llama2/{format}/{FileName(routeType)}.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) llama2 format test converts from provider response format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_from_the_provider_response(string format, string routeType)
    {
        var response = Fixtures.Text($"unit/real-responses/llama2/{format}/{FileName(routeType)}.json");

        var converted = _driver.FromFormat(response, Model(format, routeType), routeType);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/llama2/{format}/{FileName(routeType)}.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Theory(DisplayName = "ai-proxy: (unit) llama2 raw responses that cannot be read")]
    [InlineData("not json", "failed to decode llama2 response")]
    [InlineData("""{"nothing":true}""", "cannot parse response from llama2 endpoint")]
    [InlineData("""{"data":[{"generated_text":"a"},{"generated_text":"b"}]}""", "cannot parse response from llama2 endpoint")]
    [InlineData("""{"data":[{"other":"a"}]}""", "response data is empty from llama2 endpoint")]
    public void Reports_unreadable_raw_responses(string response, string error)
    {
        var converted = _driver.FromFormat(response, Model("raw", LlmRouteTypes.Chat), LlmRouteTypes.Chat);

        Assert.Equal("transformation failed from type llama2://llm/v1/chat: " + error, converted.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) llama2 raw keeps the reply after the last instruction and the usage")]
    public void Keeps_the_last_reply_and_usage()
    {
        var response = """{"data":[{"generated_text":"[INST] a [/INST] b [/INST] \n\t the answer \n"}],"usage":{"prompt_tokens":1}}""";

        var converted = _driver.FromFormat(response, Model("raw", LlmRouteTypes.Completions), LlmRouteTypes.Completions);

        JsonAssert.Same("""{"choices":[{"index":0,"text":"the answer"}],"object":"text_completion","usage":{"prompt_tokens":1}}""", converted.Value!);
    }

    [Fact(DisplayName = "ai-proxy: (unit) llama2 rejects an unknown format and raw streaming")]
    public void Rejects_unknown_formats()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        Assert.Equal("error transforming to llama2://llm/v1/chat/other", _driver.ToFormat(request, Model("other", LlmRouteTypes.Chat), LlmRouteTypes.Chat).Error);
        Assert.Equal("no transformer available from format llama2://llm/v1/chat/other", _driver.FromFormat("{}", Model("other", LlmRouteTypes.Chat), LlmRouteTypes.Chat).Error);
        Assert.Null(_driver.FromStreamEvent(new SseEvent(Data: "{}"), Model("raw", LlmRouteTypes.Chat), LlmRouteTypes.Chat).Formatted);
    }

    [Fact(DisplayName = "ai-proxy: (unit) llama2 ollama streams report token counts")]
    public void Streams_ollama_frames()
    {
        var chunk = _driver.FromStreamEvent(new SseEvent(Data: """{"model":"llama2","response":"6","done":false}"""), Model("ollama", LlmRouteTypes.Completions), LlmRouteTypes.Completions);
        var done = _driver.FromStreamEvent(new SseEvent(Data: """{"done":true,"eval_count":4,"prompt_eval_count":9}"""), Model("ollama", LlmRouteTypes.Completions), LlmRouteTypes.Completions);

        JsonAssert.Same("""{"choices":[{"text":"6","index":0}],"model":"llama2","object":"text_completion"}""", chunk.Formatted!);
        Assert.Equal(new Analytics.LlmTokenUsage(9, 4), done.Usage);
        Assert.True(_driver.StreamingHasTokenCounts);
    }

    private static LlmModelConfig Model(string format, string routeType) => new()
    {
        Name = "llama2",
        Provider = LlmProviders.Llama2,
        Options = format == "raw" && routeType == LlmRouteTypes.Chat
            ? new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, Llama2Format = format, TopP = 1, TopK = 40 }
            : new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, Llama2Format = format },
    };

    private static string FileName(string routeType) => routeType.Replace('/', '-');
}

using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Azure;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class AzureFormatTests
{
    private static readonly AzureDriver _driver = new(TestDrivers.Services);

    public static TheoryData<string, string> Formats => new()
    {
        { LlmRouteTypes.Chat, "gpt-4" },
        { LlmRouteTypes.Completions, "gpt-3.5-turbo-instruct" },
    };

    [Theory(DisplayName = "ai-proxy: (unit) azure format test converts to provider request format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_to_the_provider_request(string routeType, string modelName)
    {
        var request = Fixtures.Json($"unit/requests/{FileName(routeType)}.json");

        var converted = _driver.ToFormat(request, Model(modelName), routeType);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/azure/{FileName(routeType)}.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) azure format test converts from provider response format correctly")]
    [MemberData(nameof(Formats))]
    public void Converts_from_the_provider_response(string routeType, string modelName)
    {
        var response = Fixtures.Text($"unit/real-responses/azure/{FileName(routeType)}.json");

        var converted = _driver.FromFormat(response, Model(modelName), routeType);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/azure/{FileName(routeType)}.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure driver names itself in transformation errors")]
    public void Names_azure_in_errors()
    {
        Assert.Equal("transformation failed from type azure://llm/v1/chat: 'choices' not in llm/v1/chat response", _driver.FromFormat("""{"nothing":1}""", Model("gpt-4"), LlmRouteTypes.Chat).Error);
        Assert.Equal("no transformer for azure://preserve-nope", _driver.ToFormat([], Model("gpt-4"), "preserve-nope").Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) azure driver passes openai stream events through")]
    public void Passes_stream_events_through()
    {
        var frame = _driver.FromStreamEvent(new SseEvent(Data: """{"choices":[{"delta":{"content":"x"}}]}"""), Model("gpt-4"), LlmRouteTypes.Chat);

        Assert.Equal("""{"choices":[{"delta":{"content":"x"}}]}""", frame.Formatted);
    }

    private static LlmModelConfig Model(string name) => new()
    {
        Name = name,
        Provider = LlmProviders.Azure,
        Options = new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, TopP = 1.0 },
    };

    private static string FileName(string routeType) => routeType.Replace('/', '-');
}

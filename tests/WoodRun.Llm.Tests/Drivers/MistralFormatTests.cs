using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Mistral;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class MistralFormatTests
{
    private static readonly MistralDriver _driver = new(TestDrivers.Services);

    [Theory(DisplayName = "ai-proxy: (unit) mistral format test converts to provider request format correctly")]
    [InlineData("openai")]
    [InlineData("ollama")]
    public void Converts_to_the_provider_request(string format)
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        var converted = _driver.ToFormat(request, Model(format), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        Assert.NotNull(converted.Value!.ContentType);
        JsonAssert.Same(Fixtures.Json($"unit/expected-requests/mistral/{format}/llm-v1-chat.json"), converted.Value.Body);
    }

    [Theory(DisplayName = "ai-proxy: (unit) mistral format test converts from provider response format correctly")]
    [InlineData("openai")]
    [InlineData("ollama")]
    public void Converts_from_the_provider_response(string format)
    {
        var response = Fixtures.Text($"unit/real-responses/mistral/{format}/llm-v1-chat.json");

        var converted = _driver.FromFormat(response, Model(format), LlmRouteTypes.Chat);

        Assert.Null(converted.Error);
        var actual = JsonNode.Parse(converted.Value!)!;
        var expected = Fixtures.Json($"unit/expected-responses/mistral/{format}/llm-v1-chat.json");
        JsonAssert.Same(expected["choices"]![0]!["message"], actual["choices"]![0]!["message"]);
        JsonAssert.Same(expected["model"], actual["model"]);
    }

    [Fact(DisplayName = "ai-proxy: (unit) throws correct error when format is not supported")]
    public void Rejects_an_unsupported_route_type()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-chat.json");

        var converted = _driver.ToFormat(request, Model("ollama"), "llm/v1/chatnopenotsupported");

        Assert.Null(converted.Value);
        Assert.Equal("no transformer available to format mistral://llm/v1/chatnopenotsupported/ollama", converted.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) mistral ollama errors name a nil mistral_version")]
    public void Names_a_nil_version_in_ollama_errors()
    {
        var converted = _driver.FromFormat("not json", Model("ollama"), LlmRouteTypes.Chat);

        Assert.Equal("transformation failed from type mistral://llm/v1/chat/nil: failed to decode ollama response", converted.Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) mistral streams ollama frames and openai frames")]
    public void Streams_both_formats()
    {
        var ollama = _driver.FromStreamEvent(new SseEvent(Data: """{"model":"mistral-tiny","message":{"content":"6"},"done":false}"""), Model("ollama"), LlmRouteTypes.Chat);
        var done = _driver.FromStreamEvent(new SseEvent(Data: """{"done":true,"eval_count":4,"prompt_eval_count":9}"""), Model("ollama"), LlmRouteTypes.Chat);
        var openAi = _driver.FromStreamEvent(new SseEvent(Data: """{"choices":[]}"""), Model("openai"), LlmRouteTypes.Chat);

        JsonAssert.Same("""{"choices":[{"delta":{"content":"6"},"index":0}],"model":"mistral-tiny","object":"chat.completion.chunk"}""", ollama.Formatted!);
        Assert.Equal("[DONE]", done.Formatted);
        Assert.Equal(new Analytics.LlmTokenUsage(9, 4), done.Usage);
        Assert.Equal("""{"choices":[]}""", openAi.Formatted);
    }

    [Fact(DisplayName = "ai-proxy: (unit) mistral openai format converts completions")]
    public void Converts_completions_in_openai_format()
    {
        var request = Fixtures.Json("unit/requests/llm-v1-completions.json");

        var converted = _driver.ToFormat(request, Model("openai"), LlmRouteTypes.Completions);

        Assert.Null(converted.Error);
        Assert.Equal("mistral-tiny", converted.Value!.Body["model"]!.GetValue<string>());
    }

    private static LlmModelConfig Model(string format) => new()
    {
        Name = "mistral-tiny",
        Provider = LlmProviders.Mistral,
        Options = new LlmModelOptions { MaxTokens = 512, Temperature = 0.5, MistralFormat = format },
    };
}

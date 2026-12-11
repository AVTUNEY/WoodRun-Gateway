using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Drivers.Huggingface;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class HuggingfaceFormatTests
{
    private static readonly HuggingfaceDriver _driver = new(TestDrivers.Services);

    [Fact(DisplayName = "ai-proxy: (unit) huggingface chat request moves sampling options into parameters")]
    public void Converts_a_chat_request()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"top_k":3,"stream":false}""")!.AsObject();

        var converted = _driver.ToFormat(request, Model(useCache: true), LlmRouteTypes.Chat);

        Assert.Equal("application/json", converted.Value!.ContentType);
        JsonAssert.Same(
            """{"messages":[{"role":"user","content":"hi"}],"stream":false,"model":"mistralai/Mistral-7B-Instruct-v0.2","options":{"use_cache":true,"wait_for_model":false},"parameters":{"top_k":3,"temperature":1,"max_length":256}}""",
            converted.Value.Body.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface completions request sends the prompt as inputs")]
    public void Converts_a_completions_request()
    {
        var request = JsonNode.Parse("""{"prompt":"What are you?","parameters":{"temperature":0.2}}""")!.AsObject();

        var converted = _driver.ToFormat(request, Model(), LlmRouteTypes.Completions);

        JsonAssert.Same(
            """{"inputs":"What are you?","model":"mistralai/Mistral-7B-Instruct-v0.2","options":{"use_cache":false,"wait_for_model":true},"parameters":{"temperature":0.2,"max_new_tokens":256}}""",
            converted.Value!.Body.ToJsonString());
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface rejects unknown route types and bad parameters")]
    public void Rejects_unknown_requests()
    {
        Assert.Equal("no transformer for huggingface://preserve", _driver.ToFormat([], Model(), LlmRouteTypes.Preserve).Error);
        Assert.Equal("error transforming to huggingface://llm/v1/chat", _driver.ToFormat(JsonNode.Parse("""{"messages":[],"parameters":"x"}""")!.AsObject(), Model(), LlmRouteTypes.Chat).Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface chat response keeps only the content of each choice")]
    public void Converts_a_chat_response()
    {
        var response = """{"object":"chat.completion","choices":[{"index":0,"message":{"role":"assistant","content":"two"},"finish_reason":"eos_token"},{"message":{}}],"usage":{"prompt_tokens":26}}""";

        var converted = _driver.FromFormat(response, Model(), LlmRouteTypes.Chat);

        JsonAssert.Same(
            """{"model":"mistralai/Mistral-7B-Instruct-v0.2","object":"chat.completion","choices":[{"message":{"content":"two"},"index":0,"finish_reason":"complete"},{"message":{"content":""},"index":1,"finish_reason":"complete"}],"usage":{"prompt_tokens":26}}""",
            converted.Value!);
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface generation response becomes a message choice")]
    public void Converts_a_generation_response()
    {
        var converted = _driver.FromFormat("""[{"generated_text":"I am a model"}]""", Model(), LlmRouteTypes.Completions);

        JsonAssert.Same(
            """{"model":"mistralai/Mistral-7B-Instruct-v0.2","object":"llm/v1/completions","choices":[{"message":{"content":"I am a model"},"index":0,"finish_reason":"complete"}],"usage":{}}""",
            converted.Value!);
    }

    [Theory(DisplayName = "ai-proxy: (unit) huggingface reports model errors and bad responses")]
    [InlineData("""{"error":"Model is currently loading"}""", "API error: Model is currently loading")]
    [InlineData("""{"message":"missing field `inputs`"}""", "API error: missing field `inputs`")]
    [InlineData("""{"error":{"nested":true}}""", "unexpected_error")]
    [InlineData("""{"nothing":1}""", "Invalid response format")]
    [InlineData("not json", "Failed to decode response")]
    [InlineData("12", "unexpected_error")]
    public void Reports_errors(string response, string error)
    {
        Assert.Equal("transformation failed from type huggingface://llm/v1/chat: " + error, _driver.FromFormat(response, Model(), LlmRouteTypes.Chat).Error);
    }

    [Fact(DisplayName = "ai-proxy: (unit) huggingface stream events become openai chunks")]
    public void Converts_stream_events()
    {
        var chat = _driver.FromStreamEvent(new SseEvent(Data: """{"choices":[{"delta":{"content":"The"}}]}"""), Model(), LlmRouteTypes.Chat);
        var completion = _driver.FromStreamEvent(new SseEvent(Data: """{"token":{"text":"The"},"model":"ignored"}"""), Model(), LlmRouteTypes.Completions);
        var empty = _driver.FromStreamEvent(new SseEvent(Data: ""), Model(), LlmRouteTypes.Chat);
        var done = _driver.FromStreamEvent(new SseEvent(Data: "[DONE]"), Model(), LlmRouteTypes.Chat);

        JsonAssert.Same("""{"choices":[{"delta":{"content":"The","role":"assistant"},"index":0}],"model":"mistralai/Mistral-7B-Instruct-v0.2","object":"chat.completion.chunk"}""", chat.Formatted!);
        JsonAssert.Same("""{"choices":[{"text":"The","index":0}],"model":"mistralai/Mistral-7B-Instruct-v0.2","object":"text_completion"}""", completion.Formatted!);
        Assert.Equal(new LlmStreamFrame(null), empty);
        Assert.Null(done.Formatted);
        Assert.Equal("transformation failed from type huggingface://stream/llm/v1/chat: failed to decode stream event frame from Hugging Face", done.Error);
    }

    private static LlmModelConfig Model(bool useCache = false) => new()
    {
        Name = "mistralai/Mistral-7B-Instruct-v0.2",
        Provider = LlmProviders.Huggingface,
        Options = new LlmModelOptions
        {
            MaxTokens = 256,
            Temperature = 1.0,
            Huggingface = new LlmHuggingfaceOptions { UseCache = useCache, WaitForModel = !useCache },
        },
    };
}

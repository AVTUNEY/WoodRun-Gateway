using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers.Ollama;
using WoodRun.Llm.Schemas;
using WoodRun.Llm.Streaming;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Drivers;

public sealed class OllamaFormatTests
{
    private static readonly LlmModelConfig _model = new() { Name = "llama2", Provider = LlmProviders.Llama2, Options = new LlmModelOptions { MaxTokens = 256 } };

    [Fact]
    public void To_ollama_maps_inference_options()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"user","content":"hi"}],"max_tokens":256,"temperature":0.5,"top_k":3}""")!.AsObject();

        var converted = OllamaFormat.ToOllama(request, _model);

        JsonAssert.Same("""{"messages":[{"role":"user","content":"hi"}],"stream":false,"model":"llama2","options":{"num_predict":256,"temperature":0.5,"top_k":3}}""", converted.Value!.Body.ToJsonString());
        Assert.Equal("application/json", converted.Value.ContentType);
    }

    [Fact]
    public void To_ollama_rejects_prompt_with_messages() =>
        Assert.Equal(OllamaFormat.PromptAndMessages, OllamaFormat.ToOllama(JsonNode.Parse("""{"prompt":"a","messages":[]}""")!.AsObject(), _model).Error);

    [Fact]
    public void From_ollama_builds_an_openai_chat_response()
    {
        var response = """{"model":"llama2","created_at":"2024-01-01","message":{"role":"assistant","content":"6"},"eval_count":256,"prompt_eval_count":10}""";

        var converted = OllamaFormat.FromOllama(response, _model, LlmRouteTypes.Chat);

        JsonAssert.Same(
            """{"model":"llama2","created":"2024-01-01","usage":{"completion_tokens":256,"prompt_tokens":10,"total_tokens":266},"object":"chat.completion","choices":[{"finish_reason":"length","index":0,"message":{"role":"assistant","content":"6"}}]}""",
            converted.Value!);
        Assert.Equal("no ollama-format transformer for response type preserve", OllamaFormat.FromOllama(response, _model, LlmRouteTypes.Preserve).Error);
    }

    [Fact]
    public void From_ollama_streams_chunks_and_the_final_usage()
    {
        var chunk = OllamaFormat.FromOllamaStream(new SseEvent(Data: """{"model":"llama2","message":{"content":"6"},"done":false}"""), LlmRouteTypes.Chat);
        var done = OllamaFormat.FromOllamaStream(new SseEvent(Data: """{"done":true,"eval_count":4,"prompt_eval_count":9}"""), LlmRouteTypes.Chat);

        JsonAssert.Same("""{"choices":[{"delta":{"content":"6"},"index":0}],"model":"llama2","object":"chat.completion.chunk"}""", chunk.Formatted!);
        Assert.Equal("[DONE]", done.Formatted);
        Assert.Equal(new Analytics.LlmTokenUsage(9, 4), done.Usage);
    }
}

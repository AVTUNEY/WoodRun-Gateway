using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Requests;

public sealed class LlmRequestFormatsTests
{
    private const string Chat = """{"messages":[{"role":"system","content":"You are a mathematician."},{"role":"assistant","content":"What is 1 + 1?"}]}""";
    private const string DoubleFormat = """{"messages":[{"role":"system","content":"You are a mathematician."},{"role":"assistant","content":"What is 1 + 1?"}],"prompt":"Hi world"}""";

    [Fact(DisplayName = "ai-proxy: (unit) llm/v1/chat message is compatible with llm/v1/chat route")]
    public void Chat_is_compatible_with_chat() => Assert.Null(LlmRequestFormats.CheckCompatible(Parse(Chat), "llm/v1/chat"));

    [Fact(DisplayName = "ai-proxy: (unit) llm/v1/chat message is not compatible with llm/v1/completions route")]
    public void Chat_is_not_compatible_with_completions() =>
        Assert.Equal("[llm/v1/chat] message format is not compatible with [llm/v1/completions] route type", LlmRequestFormats.CheckCompatible(Parse(Chat), "llm/v1/completions"));

    [Fact(DisplayName = "ai-proxy: (unit) double-format message is denied")]
    public void Double_format_is_denied() =>
        Assert.Equal("request matches multiple LLM request formats", LlmRequestFormats.CheckCompatible(Parse(DoubleFormat), "llm/v1/completions"));

    [Fact(DisplayName = "ai-proxy: (unit) an unrecognised request format is denied")]
    public void Unknown_format_is_denied() =>
        Assert.Equal("request format not recognised", LlmRequestFormats.CheckCompatible(Parse("""{"messages":[]}"""), "llm/v1/chat"));

    [Fact(DisplayName = "ai-proxy: (unit) produces a correct default config merge")]
    public void Merges_config_defaults()
    {
        var request = Parse("""{"messages":[{"role":"system","content":"You are a mathematician."}],"max_tokens":256,"temperature":0.1,"top_p":0.2,"some_extra_param":"string_val","another_extra_param":0.5}""");

        var merged = LlmConfigDefaults.Merge(request, new Schemas.LlmModelOptions { MaxTokens = 1024, TopP = 0.5 });
        merged.Remove("messages");

        JsonAssert.Same("""{"max_tokens":1024,"temperature":0.1,"top_p":0.5,"some_extra_param":"string_val","another_extra_param":0.5}""", merged.ToJsonString());
    }

    private static JsonObject Parse(string json) => JsonNode.Parse(json)!.AsObject();
}

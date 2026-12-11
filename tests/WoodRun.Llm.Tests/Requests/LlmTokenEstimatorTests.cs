using System.Text.Json.Nodes;
using WoodRun.Llm.Requests;

namespace WoodRun.Llm.Tests.Requests;

public sealed class LlmTokenEstimatorTests
{
    private static readonly string _apples = string.Concat(Enumerable.Repeat("apple ", 10));
    private static readonly string _bananas = string.Concat(Enumerable.Repeat("banana ", 10));

    [Fact(DisplayName = "ai-proxy: (unit) count_words normal prompts")]
    public void Counts_words_in_text() => Assert.Equal(10, LlmTokenEstimator.CountWords(JsonValue.Create(_apples)));

    [Fact(DisplayName = "ai-proxy: (unit) count_words multi-modal prompts")]
    public void Counts_words_in_multi_modal_content()
    {
        Assert.Equal(10, LlmTokenEstimator.CountWords(new JsonArray(Part("text", _apples))));
        Assert.Equal(20, LlmTokenEstimator.CountWords(new JsonArray(Part("text", _apples), Part("text", _bananas))));
        Assert.Equal(10, LlmTokenEstimator.CountWords(new JsonArray(Part("not_text", _apples), Part("text", _bananas), new JsonObject { ["type"] = "text" })));
    }

    [Fact(DisplayName = "ai-proxy: (unit) calculate_cost estimates streaming prompts with a 1.8 factor")]
    public void Estimates_prompt_tokens()
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"system","content":"You are a helpful assistant."},{"role":"user","content":"What is 1 + 1?"}]}""")!.AsObject();

        Assert.Equal(18, LlmTokenEstimator.CalculateCost(request, 1.8).Value);
        Assert.Equal(10, LlmTokenEstimator.CalculateCost(request, 1.0).Value);
    }

    [Fact(DisplayName = "ai-proxy: (unit) calculate_cost rejects invalid prompts")]
    public void Rejects_invalid_prompts()
    {
        Assert.Equal("Invalid request format", LlmTokenEstimator.CalculateCost(JsonNode.Parse("""{"prompt":{"a":1}}""")!.AsObject(), 1.0).Error);
        Assert.Equal(3, LlmTokenEstimator.CalculateCost(JsonNode.Parse("""{"prompt":["one two",1]}""")!.AsObject(), 1.0).Value);
        Assert.Equal("cannot calculate tokens on empty request", LlmTokenEstimator.CalculateCost(null, 1.0).Error);
    }

    private static JsonObject Part(string type, string text) => new() { ["type"] = type, ["text"] = text };
}

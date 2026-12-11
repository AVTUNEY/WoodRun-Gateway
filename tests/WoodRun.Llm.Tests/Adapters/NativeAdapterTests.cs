using System.Text.Json.Nodes;
using WoodRun.Llm.Adapters.Bedrock;
using WoodRun.Llm.Adapters.Gemini;
using WoodRun.Llm.Tests.Support;

namespace WoodRun.Llm.Tests.Adapters;

public sealed class NativeAdapterTests
{
    private const string GeminiPath = "/v1/projects/fake-project-010101/locations/us-central1/publishers/google/models/gemini-1.5-pro:";

    [Theory(DisplayName = "ai-proxy: (unit) adapters.bedrock good full")]
    [InlineData("converse", "native/target/target-openai-complete.json")]
    [InlineData("converse-stream", "native/target/target-openai-complete-stream.json")]
    public void Converts_bedrock_requests(string operation, string target)
    {
        var request = Fixtures.Json("native/bedrock/request/with-functions-and-chatter.json");
        var captures = new Dictionary<string, string> { ["model"] = "cohere.command-r-v1:0", ["operation"] = operation };

        var converted = BedrockFormatAdapter.ToOpenAiRequest(request, "/bedrock/model/cohere.command-r-v1%3A0/" + operation, captures);

        var expected = Fixtures.Json(target);
        expected["model"] = "cohere.command-r-v1:0";
        JsonAssert.Same(expected, converted);
    }

    [Theory(DisplayName = "ai-proxy: (unit) adapters.gemini good full")]
    [InlineData("generateContent", "native/target/target-openai-complete.json")]
    [InlineData("streamGenerateContent", "native/target/target-openai-complete-stream.json")]
    public void Converts_gemini_requests(string operation, string target)
    {
        var request = Fixtures.Json("native/gemini/request/with-functions-and-chatter.json");
        var captures = new Dictionary<string, string> { ["model"] = "gemini-1.5-pro", ["operation"] = operation };

        var converted = GeminiFormatAdapter.ToOpenAiRequest(request, GeminiPath + operation, captures);

        var expected = Fixtures.Json(target);
        foreach (var message in expected["messages"]!.AsArray().Select(static message => message!.AsObject()))
        {
            message.Remove("tool_call_id");
            foreach (var call in message["tool_calls"]?.AsArray() ?? [])
            {
                call!.AsObject().Remove("id");
            }
        }

        foreach (var message in converted["messages"]!.AsArray())
        {
            foreach (var call in message!["tool_calls"]?.AsArray() ?? [])
            {
                call!["function"]!.AsObject().Remove("id");
            }
        }

        JsonAssert.Same(expected, converted);
    }

    [Fact(DisplayName = "adapters: the model and operation fall back to the request path")]
    public void Reads_the_model_from_the_path()
    {
        var bedrock = BedrockFormatAdapter.ToOpenAiRequest([], "/bedrock-native/model/aws-titan-v1%3A0/converse-stream", null);
        var gemini = GeminiFormatAdapter.ToOpenAiRequest([], "/gemini-native/models/gemini-1.5-flash:streamGenerateContent", null);
        var unknown = BedrockFormatAdapter.ToOpenAiRequest([], "/nothing", null);

        JsonAssert.Same("""{"model":"aws-titan-v1:0","stream":true}""", bedrock.ToJsonString());
        JsonAssert.Same("""{"model":"gemini-1.5-flash","stream":true}""", gemini.ToJsonString());
        JsonAssert.Same("""{"model":"","stream":false}""", unknown.ToJsonString());
    }

    [Fact(DisplayName = "adapters: native responses report token usage and the Gemini model version")]
    public void Extracts_metadata()
    {
        var gemini = new GeminiFormatAdapter();
        var bedrock = new BedrockFormatAdapter();

        Assert.Equal((2d, 11d), Tokens(gemini.ExtractMetadata("""{"usageMetadata":{"promptTokenCount":2,"candidatesTokenCount":11},"modelVersion":"gemini-1.5-flash-002"}""")));
        Assert.Equal("gemini-1.5-flash-002", gemini.ExtractResponseModel("""{"modelVersion":"gemini-1.5-flash-002"}"""));
        Assert.Equal((410d, 115d), Tokens(bedrock.ExtractMetadata("""{"usage":{"inputTokens":410,"outputTokens":115}}""")));
        Assert.Equal((0d, 0d), Tokens(bedrock.ExtractMetadata("{}")));
        Assert.Null(bedrock.ExtractResponseModel("{}"));
        Assert.False(bedrock.ExtractMetadata("not json").IsSuccess);
        Assert.True(gemini.IsCompatible("gemini") && bedrock.IsCompatible("bedrock") && !gemini.IsCompatible("bedrock"));
    }

    private static (double?, double?) Tokens(LlmResult<Analytics.LlmTokenUsage> usage) => (usage.Value!.PromptTokens, usage.Value.CompletionTokens);
}

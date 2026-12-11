using System.Text.Json.Nodes;
using WoodRun.Llm.Client;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiResponseTransformer;

public sealed class AiResponseTransformerUnitTests(FakeOpenAiFixture fixture) : IClassFixture<FakeOpenAiFixture>
{
    [Fact(DisplayName = "ai-response-transformer: (unit) openai transformer tests, specific response, transforms request based on LLM instructions, with response transformation instructions format")]
    public async Task Parses_response_instructions()
    {
        var client = AiTransformerClients.Create(AiTransformerConfigs.OpenAi(fixture.Upstream.Url("/instructions")), "ai-response-transformer");

        var result = await client.IntrospectBodyAsync(AiTransformerClients.Context(), AiTransformerConfigs.RequestBody, AiResponseTransformerExpectations.SystemPrompt);

        Assert.Null(result.Error);
        var table = AiCjson.Decode(result.Value!);
        var expected = new JsonObject
        {
            ["body"] = AiResponseTransformerExpectations.Body,
            ["status"] = 209,
            ["headers"] = new JsonObject { ["content-type"] = "application/xml" },
        };
        AiJson.Same(expected, table);
        AssertInstructions(LlmClient.ParseJsonInstructions(result.Value!));
        AssertInstructions(LlmClient.ParseJsonInstructions(table));
    }

    private static void AssertInstructions(WoodRun.Llm.LlmResult<LlmResponseInstructions> parsed)
    {
        Assert.Null(parsed.Error);
        AiJson.Same(new JsonObject { ["content-type"] = "application/xml" }, parsed.Value!.Headers);
        Assert.Equal(209, parsed.Value.Status.GetValue<double>());
        Assert.Equal(AiResponseTransformerExpectations.Body, parsed.Value.Body!.GetValue<string>());
    }
}

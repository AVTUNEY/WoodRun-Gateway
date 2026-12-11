using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.AiProxy;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorChainTests(AiPromptDecoratorChainFixture fixture) : IClassFixture<AiPromptDecoratorChainFixture>
{
    [Fact(DisplayName = "ai prompt plugins: template, decorator, guard and ai-proxy run in priority order on one request")]
    public async Task Runs_the_prompt_plugins_before_ai_proxy()
    {
        using var response = await AiRequests.SendAsync(fixture.Environment.Proxy, "/chain", """{"messages":"{template://cheese}","properties":{"cheese":"cheddar"}}""");

        await OpenAiAssertions.GoodChatAsync(response);
        var sent = fixture.Environment.Upstream.Last(AiPromptDecoratorChainFixture.ChatPath)!.Json!;
        AiJson.Same(
            JsonNode.Parse("""[{"role":"system","content":"You run a cheese shop."},{"role":"user","content":"Tell me about cheddar."}]"""),
            sent["messages"]);
        Assert.Equal("gpt-3.5-turbo", sent["model"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai prompt plugins: the guard checks the templated and decorated prompt")]
    public async Task Guards_the_rendered_prompt()
    {
        using var response = await AiRequests.SendAsync(fixture.Environment.Proxy, "/chain", """{"messages":"{template://cheese}","properties":{"cheese":"edam"}}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        AiJson.Same(JsonNode.Parse("""{"error":{"message":"bad request"}}"""), body);
    }
}

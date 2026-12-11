using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorAccessTests(AiPromptDecoratorFixture fixture) : IClassFixture<AiPromptDecoratorFixture>
{
    private const string FlatChat = """{"messages":[{"role":"user","content":"I think that cheddar is the best cheese."},{"role":"assistant","content":"No, brie is the best cheese."},{"role":"user","content":"Why brie?"}]}""";

    [Fact(DisplayName = "ai-prompt-decorator: (access) request modifies the LLM chat request - prepend")]
    public async Task Prepends()
    {
        var (messages, ctx) = await SendAsync("/prepend");

        Same("""{"content":"Prepend text 1 here.","role":"system"}""", messages[0]);
        Same("""{"content":"Prepend text 2 here.","role":"system"}""", messages[1]);
        AssertContext(ctx, "Prepend text 1 here", "Prepend text 2 here");
    }

    [Fact(DisplayName = "ai-prompt-decorator: (access) request modifies the LLM chat request - append")]
    public async Task Appends()
    {
        var (messages, ctx) = await SendAsync("/append");

        Same("""{"content":"Append text 1 here.","role":"assistant"}""", messages[^2]);
        Same("""{"content":"Append text 2 here.","role":"user"}""", messages[^1]);
        AssertContext(ctx, "Append text 1 here", "Append text 2 here");
    }

    [Fact(DisplayName = "ai-prompt-decorator: (access) request modifies the LLM chat request - both")]
    public async Task Prepends_and_appends()
    {
        var (messages, ctx) = await SendAsync("/both");

        Same("""{"content":"Prepend text 1 here.","role":"system"}""", messages[0]);
        Same("""{"content":"Prepend text 2 here.","role":"assistant"}""", messages[1]);
        Same("""{"content":"Append text 3 here.","role":"assistant"}""", messages[^2]);
        Same("""{"content":"Append text 4 here.","role":"user"}""", messages[^1]);
        AssertContext(ctx, "Prepend text 1 here", "Prepend text 2 here", "Append text 3 here", "Append text 4 here");
    }

    private async Task<(JsonNode?[] Messages, string Context)> SendAsync(string path)
    {
        using var response = await AiRequests.SendAsync(fixture.Environment.Proxy, path, FlatChat);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var sent = await AiEcho.SentBodyAsync(response);
        var ctx = AiRequests.Header(response, AiPromptDecoratorCtxChecker.Header);
        Assert.NotNull(ctx);
        return ([.. sent["messages"]!.AsArray()], Uri.UnescapeDataString(ctx));
    }

    private static void AssertContext(string ctx, params string[] texts)
    {
        Assert.StartsWith("decorate-prompt ", ctx, StringComparison.Ordinal);
        foreach (var text in texts)
        {
            Assert.Contains(text, ctx, StringComparison.Ordinal);
        }
    }

    private static void Same(string expected, JsonNode? actual) => AiJson.Same(JsonNode.Parse(expected), actual);
}

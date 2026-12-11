using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptTemplate;

public sealed class AiPromptTemplateAccessTests(AiPromptTemplateFixture fixture) : IClassFixture<AiPromptTemplateFixture>
{
    private const string Untemplated = """{"messages":[{"role":"system","content":"Arbitrary content"}]}""";

    [Fact(DisplayName = "ai-prompt-template: (access) request templates a chat message")]
    public async Task Templates_a_chat_message()
    {
        using var response = await SendAsync("/test1/request", """{"messages":"{template://developer-chat}","properties":{"language":"python","program":"flask web server"}}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AiJson.Same(
            JsonNode.Parse("""{"messages":[{"role":"system","content":"You are a flask web server expert, in python programming language."},{"role":"user","content":"Write me a flask web server program."}]}"""),
            await AiEcho.SentBodyAsync(response));
    }

    [Fact(DisplayName = "ai-prompt-template: (access) request templates a completions message")]
    public async Task Templates_a_completions_message()
    {
        using var response = await SendAsync("/test1/request", """{"messages":"{template://developer-completions}","properties":{"language":"python","program":"flask web server"}}""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AiJson.Same(JsonNode.Parse("""{"prompt":"You are a python programming expert. Make me a flask web server program."}"""), await AiEcho.SentBodyAsync(response));
    }

    [Fact(DisplayName = "ai-prompt-template: (access) request blocks when 'allow_untemplated_requests' is OFF")]
    public Task Blocks_untemplated_requests() =>
        ExpectErrorAsync("/test2/request", Untemplated, "this LLM route only supports templated requests");

    [Fact(DisplayName = "ai-prompt-template: (access) request doesn't block when 'allow_untemplated_requests' is ON")]
    public async Task Allows_untemplated_requests()
    {
        using var response = await SendAsync("/test1/request", Untemplated);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AiJson.Same(JsonNode.Parse(Untemplated), (await AiEcho.ReadAsync(response))["post_data"]!["params"]);
    }

    [Fact(DisplayName = "ai-prompt-template: (access) request errors with a not found template")]
    public Task Fails_on_unknown_template() => ExpectErrorAsync(
        "/test2/request",
        """{"messages":"{template://developer-doesnt-exist}","properties":{"language":"python","program":"flask web server"}}""",
        "could not find template name [developer-doesnt-exist]");

    [Fact(DisplayName = "ai-prompt-template: (access) request still errors with a not found template when 'allow_untemplated_requests' is ON")]
    public Task Fails_on_unknown_template_when_allowed() =>
        ExpectErrorAsync("/test1/request", """{"messages":"{template://not_found}"}""", "could not find template name [not_found]");

    [Fact(DisplayName = "ai-prompt-template: (access) request errors with missing template parameter")]
    public Task Fails_on_missing_parameter() => ExpectErrorAsync(
        "/test1/request",
        """{"messages":"{template://developer-chat}","properties":{"language":"python"}}""",
        "missing template parameters: [program]");

    [Fact(DisplayName = "ai-prompt-template: (access) request errors with multiple missing template parameters")]
    public async Task Fails_on_missing_parameters()
    {
        using var response = await SendAsync("/test1/request", """{"messages":"{template://developer-chat}","properties":{"nothing":"no"}}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var message = (await AiEcho.ReadAsync(response))["error"]!["message"]!.GetValue<string>();
        Assert.Matches(@"^missing template parameters: \[.*\], \[.*\]", message);
    }

    [Fact(DisplayName = "ai-prompt-template: (access) request fails with non-json request")]
    public Task Fails_on_non_json() =>
        ExpectErrorAsync("/test1/request", "template: programmer, property: hi", "this LLM route only supports application/json requests", "text/plain");

    [Fact(DisplayName = "ai-prompt-template: (access) request fails with non llm/v1/chat or llm/v1/completions request")]
    public Task Fails_on_unknown_format() => ExpectErrorAsync(
        "/test1/request",
        """{"programmer":"hi"}""",
        "only 'llm/v1/chat' and 'llm/v1/completions' formats are supported for templating");

    [Fact(DisplayName = "ai-prompt-template: (access) request fails with multiple types of prompt")]
    public Task Fails_on_both_formats() => ExpectErrorAsync(
        "/test1/request",
        """{"messages":"{template://developer-chat}","prompt":"{template://developer-prompt}","properties":{"nothing":"no"}}""",
        "cannot run 'messages' and 'prompt' templates at the same time");

    private async Task ExpectErrorAsync(string path, string body, string message, string contentType = "application/json")
    {
        using var response = await SendAsync(path, body, contentType);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AiJson.Same(new JsonObject { ["error"] = new JsonObject { ["message"] = message } }, await AiEcho.ReadAsync(response));
    }

    private async Task<HttpResponseMessage> SendAsync(string path, string body, string contentType = "application/json")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return await fixture.Environment.Proxy.SendAsync(request, TestContext.Current.CancellationToken);
    }
}

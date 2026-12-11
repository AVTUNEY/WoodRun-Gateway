using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiResponseTransformer;

public sealed class AiResponseTransformerAccessTests(AiResponseTransformerFixture fixture) : IClassFixture<AiResponseTransformerFixture>
{
    private const string Name = "ai-response-transformer";

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration transforms request based on LLM instructions, with response transformation instructions format")]
    public Task Applies_response_instructions() => ExpectInstructionsAsync("/echo-parse-instructions");

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration transforms request based on LLM instructions, without response instructions")]
    public async Task Replaces_the_body()
    {
        using var response = await SendAsync("/echo-flat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AiJson.Same(JsonNode.Parse(AiTransformerConfigs.ExpectedFlat), await AiEcho.ReadAsync(response));
    }

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration logs statistics")]
    public async Task Logs_statistics()
    {
        var mark = fixture.StatsLog.Mark();
        using var response = await SendAsync("/echo-flat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AiEcho.ReadAsync(response);
        var log = await fixture.StatsLog.NextEntryAsync(mark);
        AiTransformerStatistics.AssertLogged(log, Name, AiTransformerStatistics.Expected(Name, AiResponseTransformerFixture.FlatPluginId, "openai", "gpt-3.5-turbo-0613", 25, 12, 0.00037));
    }

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration fails properly when json instructions are bad")]
    public async Task Fails_on_bad_instructions()
    {
        using var response = await SendAsync("/echo-bad-instructions");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        AiJson.Same(Error(AiResponseTransformerExpectations.BadInstructions), await AiEcho.ReadAsync(response));
    }

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration succeeds extracting json instructions when bad")]
    public Task Extracts_bad_instructions() => ExpectInstructionsAsync("/echo-bad-instructions-parse-out");

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration bad request from LLM")]
    public Task Reports_a_bad_request() => ExpectErrorAsync("/echo-bad-request", "failed to introspect request with AI service: status code 400");

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration fails Gemini content-safety")]
    public async Task Fails_gemini_content_safety()
    {
        AiTransformerStatistics.SkipWithoutDriver("gemini");
        using var response = await SendAsync("/echo-fails-safety");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var message = (await AiEcho.ReadAsync(response))["error"]!["message"]!.GetValue<string>();
        Assert.Matches(".*transformation generation candidate breached Gemini content safety.*", message);
    }

    [Fact(DisplayName = "ai-response-transformer: (access) openai response transformer integration internal server error from LLM")]
    public Task Reports_an_internal_server_error() => ExpectErrorAsync("/echo-internal-server-error", "failed to introspect request with AI service: status code 500");

    private async Task ExpectInstructionsAsync(string path)
    {
        using var response = await SendAsync(path);

        Assert.Equal((HttpStatusCode)209, response.StatusCode);
        Assert.Equal(AiResponseTransformerExpectations.Body, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("application/xml", AiRequests.Header(response, "Content-Type"));
    }

    private async Task ExpectErrorAsync(string path, string message)
    {
        using var response = await SendAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AiJson.Same(Error(message), await AiEcho.ReadAsync(response));
    }

    private static JsonObject Error(string message) => new() { ["error"] = new JsonObject { ["message"] = message } };

    private Task<HttpResponseMessage> SendAsync(string path) => AiRequests.SendAsync(fixture.Environment.Proxy, path, AiTransformerConfigs.RequestBody);
}

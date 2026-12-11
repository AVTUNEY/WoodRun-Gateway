using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiRequestTransformer;

public sealed class AiRequestTransformerAccessTests(AiRequestTransformerFixture fixture) : IClassFixture<AiRequestTransformerFixture>
{
    private const string Name = "ai-request-transformer";

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration transforms properly from LLM")]
    public async Task Transforms_from_the_llm()
    {
        using var response = await SendAsync("/echo-flat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AiJson.Same(JsonNode.Parse(AiTransformerConfigs.ExpectedFlat), (await AiEcho.ReadAsync(response))["post_data"]!["params"]);
    }

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration logs statistics - openai format")]
    public async Task Logs_openai_statistics()
    {
        var mark = fixture.StatsLog.Mark();
        using var response = await SendAsync("/echo-flat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AiEcho.ReadAsync(response);
        var log = await fixture.StatsLog.NextEntryAsync(mark);
        AiTransformerStatistics.AssertLogged(log, Name, AiTransformerStatistics.Expected(Name, AiRequestTransformerFixture.OpenAiPluginId, "openai", "gpt-3.5-turbo-0613", 25, 12, 0.00037));
    }

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration logs statistics - non-openai format")]
    public async Task Logs_gemini_statistics()
    {
        AiTransformerStatistics.SkipWithoutDriver("gemini");
        var mark = fixture.GeminiStatsLog.Mark();
        using var response = await SendAsync("/gemini-echo-flat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await AiEcho.ReadAsync(response);
        var log = await fixture.GeminiStatsLog.NextEntryAsync(mark);
        AiTransformerStatistics.AssertLogged(log, Name, AiTransformerStatistics.Expected(Name, AiRequestTransformerFixture.GeminiPluginId, "gemini", "gemini-1.5-flash", 2, 11, 0.00026));
    }

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration bad request from LLM")]
    public Task Reports_a_bad_request() => ExpectErrorAsync("/echo-bad-request", "failed to introspect request with AI service: status code 400");

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration fails Gemini content-safety")]
    public async Task Fails_gemini_content_safety()
    {
        AiTransformerStatistics.SkipWithoutDriver("gemini");
        using var response = await SendAsync("/echo-fails-safety");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var message = (await AiEcho.ReadAsync(response))["error"]!["message"]!.GetValue<string>();
        Assert.Matches(".*transformation generation candidate breached Gemini content safety.*", message);
    }

    [Fact(DisplayName = "ai-request-transformer: (access) openai response transformer integration internal server error from LLM")]
    public Task Reports_an_internal_server_error() => ExpectErrorAsync("/echo-internal-server-error", "failed to introspect request with AI service: status code 500");

    private async Task ExpectErrorAsync(string path, string message)
    {
        using var response = await SendAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AiJson.Same(new JsonObject { ["error"] = new JsonObject { ["message"] = message } }, await AiEcho.ReadAsync(response));
    }

    private Task<HttpResponseMessage> SendAsync(string path) => AiRequests.SendAsync(fixture.Environment.Proxy, path, AiTransformerConfigs.RequestBody);
}

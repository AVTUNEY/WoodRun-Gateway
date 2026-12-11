using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiAuthMethodsTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    [Theory(DisplayName = "ai-proxy: (access) openai different auth methods works with query param auth")]
    [InlineData("/openai/llm/v1/completions/query-param-auth")]
    [InlineData("/openai/llm/v1/completions/query-param-auth?apikey=openai-key")]
    [InlineData("/openai/llm/v1/completions/query-param-auth-no-allow-override?apikey=openai-key")]
    [InlineData("/openai/llm/v1/completions/query-param-auth-no-allow-override?apikey=wrong")]
    public async Task Accepts_query_auth(string path)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Completions("good"));

        await OpenAiAssertions.GoodCompletionAsync(response);
        Assert.Equal("?apikey=openai-key", fixture.Upstream.Last("/llm/v1/completions/good")!.Query);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai different auth methods works with query param auth with client wrong auth parm")]
    public async Task Keeps_the_client_query_auth_when_overriding_is_allowed()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/completions/query-param-auth?apikey=wrong", AiFixtures.Completions("good"));

        await AssertUnauthorizedAsync(response);
    }

    [Theory(DisplayName = "ai-proxy: (access) openai different auth methods works with post body auth")]
    [InlineData("/openai/llm/v1/completions/post-body-auth", null)]
    [InlineData("/openai/llm/v1/completions/post-body-auth", "openai-key")]
    [InlineData("/openai/llm/v1/completions/post-body-auth-no-allow-override", "openai-key")]
    [InlineData("/openai/llm/v1/completions/post-body-auth-no-allow-override", "wrong")]
    public async Task Accepts_body_auth(string path, string? clientKey)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, Body(clientKey));

        await OpenAiAssertions.GoodCompletionAsync(response);
        Assert.Equal("openai-key", fixture.Upstream.Last("/llm/v1/completions/good")!.Json!["apikey"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) openai different auth methods works with post body auth with client wrong auth body")]
    public async Task Keeps_the_client_body_auth_when_overriding_is_allowed()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/completions/post-body-auth", Body("wrong"));

        await AssertUnauthorizedAsync(response);
    }

    private static string Body(string? clientKey)
    {
        var body = JsonNode.Parse(AiFixtures.Completions("good"))!.AsObject();
        if (clientKey is not null)
        {
            body["apikey"] = clientKey;
        }

        return body.ToJsonString();
    }

    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var json = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        Assert.Equal("invalid_api_key", json["error"]!["code"]!.GetValue<string>());
    }
}

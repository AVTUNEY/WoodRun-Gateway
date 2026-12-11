using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class AzureChatTests(AzureFixture fixture) : IClassFixture<AzureFixture>
{
    [Fact(DisplayName = "ai-proxy: (access) azure general internal_server_error request")]
    public async Task Passes_upstream_errors_through()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/chat/internal_server_error", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.NotEmpty(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory(DisplayName = "ai-proxy: (access) azure unauthorized requests")]
    [InlineData("/azure/llm/v1/chat/unauthorized", null)]
    [InlineData("/azure/llm/v1/chat/good", "wrong")]
    public async Task Rejects_wrong_keys(string path, string? clientKey)
    {
        var headers = clientKey is null ? [] : new[] { ("api-key", clientKey) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), headers);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_api_key", (await ReadJsonAsync(response))["error"]!["code"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) azure llm/v1/chat good request")]
    [InlineData("/azure/llm/v1/chat/good", null)]
    [InlineData("/azure/llm/v1/chat/good", "azure-key")]
    [InlineData("/azure/llm/v1/chat/good-no-allow-override", "azure-key")]
    [InlineData("/azure/llm/v1/chat/good-no-allow-override", "wrong")]
    public async Task Proxies_a_good_request(string path, string? clientKey)
    {
        var headers = clientKey is null ? [] : new[] { ("api-key", clientKey) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Chat("good"), headers);

        await OpenAiAssertions.GoodChatAsync(response);
        var upstream = fixture.Upstream.Last("/llm/v1/chat/good")!;
        Assert.Equal("?api-version=2023-05-15", upstream.Query);
        Assert.Equal("gzip, identity", upstream.Headers["accept-encoding"]);
        Assert.Equal("gpt-3.5-turbo", upstream.Json!["model"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) azure llm/v1/chat bad upstream response")]
    public async Task Reports_a_bad_upstream_response()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/chat/bad_upstream_response", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("transformation failed from type azure://llm/v1/chat: 'choices' not in llm/v1/chat response", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) azure llm/v1/chat bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/chat/bad_request", AiFixtures.Chat("bad_request"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) azure statistics carry the instance, deployment and api version")]
    public async Task Logs_azure_metadata()
    {
        var mark = fixture.StatsLog.Mark();
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/azure/llm/v1/chat/good", AiFixtures.Chat("good"));

        await OpenAiAssertions.GoodChatAsync(response);
        var meta = (await fixture.StatsLog.NextEntryAsync(mark))["ai"]!["proxy"]!["meta"]!;
        Assert.Equal("azure", meta["provider_name"]!.GetValue<string>());
        Assert.Equal(AzureRoutes.StatsPluginId, meta["plugin_id"]!.GetValue<string>());
        Assert.Equal("001-woodrun-t", meta["azure_instance_id"]!.GetValue<string>());
        Assert.Equal("gpt-3.5-custom", meta["azure_deployment_id"]!.GetValue<string>());
        Assert.Equal("2023-05-15", meta["azure_api_version"]!.GetValue<string>());
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}

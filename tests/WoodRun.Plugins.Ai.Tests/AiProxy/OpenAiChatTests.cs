using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiChatTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    private const string ModelHeader = "X-WoodRun-LLM-Model";

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat good request")]
    public async Task Proxies_a_good_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good", AiFixtures.Chat("good"));

        await OpenAiAssertions.GoodChatAsync(response);
        Assert.Equal("openai/gpt-3.5-turbo", AiRequests.Header(response, ModelHeader));
        var upstream = fixture.Upstream.Last("/llm/v1/chat/good")!;
        Assert.Equal("gpt-3.5-turbo", upstream.Json!["model"]!.GetValue<string>());
        Assert.Equal("gzip, identity", upstream.Headers["accept-encoding"]);
        Assert.Equal("Bearer openai-key", upstream.Headers["authorization"]);
        Assert.Equal("127.0.0.1", upstream.Headers["host"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat good request with http2")]
    public async Task Proxies_over_http2()
    {
        using var handler = new SocketsHttpHandler { SslOptions = { RemoteCertificateValidationCallback = static (_, certificate, _, _) => certificate is not null } };
        using var client = new HttpClient(handler) { BaseAddress = fixture.Gateway.ProxySsl, DefaultRequestVersion = HttpVersion.Version20, DefaultVersionPolicy = HttpVersionPolicy.RequestVersionExact };
        client.DefaultRequestHeaders.Host = "example.test";

        using var response = await AiRequests.SendAsync(client, "/openai/llm/v1/chat/good", AiFixtures.Chat("good"));

        var json = await OpenAiAssertions.GoodChatAsync(response);
        Assert.Equal(HttpVersion.Version20, response.Version);
        Assert.Null(json["message"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat good request, parses model of cjson.null")]
    public async Task Accepts_a_null_model()
    {
        var body = JsonNode.Parse(AiFixtures.Chat("good"))!.AsObject();
        body["model"] = null;

        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good", body.ToJsonString());

        await OpenAiAssertions.GoodChatAsync(response);
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat tries to override configured model")]
    public async Task Rejects_another_model()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good", AiFixtures.Chat("good_own_model"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AiJson.Same(JsonNode.Parse("""{"error":{"message":"cannot use own model - must be: gpt-3.5-turbo"}}"""), await ReadJsonAsync(response));
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat bad upstream response")]
    public async Task Reports_a_bad_upstream_response()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/bad_upstream_response", AiFixtures.Chat("good"));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal("transformation failed from type openai://llm/v1/chat: 'choices' not in llm/v1/chat response", json["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat bad request")]
    public async Task Rejects_a_bad_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/bad_request", AiFixtures.Chat("bad_request"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat good request setting model from client body")]
    public async Task Takes_the_model_from_the_client()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good-no-model-param", AiFixtures.Chat("good_own_model"));

        await OpenAiAssertions.GoodChatAsync(response);
        Assert.Equal("openai/try-to-override-the-model", AiRequests.Header(response, ModelHeader));
    }

    [Fact(DisplayName = "ai-proxy: (access) openai llm/v1/chat #REGRESSION user defined model doesn't pollute long lived config table")]
    public async Task Does_not_keep_client_models()
    {
        var body = JsonNode.Parse(AiFixtures.Chat("good_own_model"))!.AsObject();
        for (var index = 1; index <= 10; index++)
        {
            var model = $"random-model-{Environment.TickCount64}-{index}";
            body["model"] = model;

            using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/openai/llm/v1/chat/good-no-model-param", body.ToJsonString());

            await OpenAiAssertions.GoodChatAsync(response);
            Assert.Equal("openai/" + model, AiRequests.Header(response, ModelHeader));
        }
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}

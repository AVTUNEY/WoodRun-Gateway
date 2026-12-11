using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class HuggingfaceTests(HuggingfaceFixture fixture) : IClassFixture<HuggingfaceFixture>
{
    private const string ModelName = "mistralai/Mistral-7B-Instruct-v0.2";

    [Fact(DisplayName = "ai-proxy: (access) huggingface llm/v1/chat good request")]
    public async Task Proxies_a_good_chat_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/huggingface/llm/v1/chat/good", AiFixtures.Text("huggingface/llm-v1-chat/requests/good.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(ModelName, json["model"]!.GetValue<string>());
        Assert.Equal("chat.completion", json["object"]!.GetValue<string>());
        Assert.Equal(
            " The sum of 1 + 1 is 2. This is a basic arithmetic operation and the answer is always the same: adding one to one results in having two in total.",
            json["choices"]![0]!["message"]!["content"]!.GetValue<string>());
        var upstream = fixture.Upstream.Last("/v1/chat/completions")!.Json!;
        AiJson.Same(JsonNode.Parse("""{"use_cache":false,"wait_for_model":true}"""), upstream["options"]);
        AiJson.Same(JsonNode.Parse("""{"temperature":1.0,"max_length":256}"""), upstream["parameters"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) huggingface llm/v1/completions good request")]
    public async Task Proxies_a_good_completions_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/huggingface/llm/v1/completions/good", AiFixtures.Text("huggingface/llm-v1-completions/requests/good.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await ReadJsonAsync(response);
        Assert.Equal(ModelName, json["model"]!.GetValue<string>());
        Assert.Equal("llm/v1/completions", json["object"]!.GetValue<string>());
        Assert.Equal("I am a language model AI created by Mistral AI", json["choices"]![0]!["message"]!["content"]!.GetValue<string>());
        Assert.Equal("What are you?", fixture.Upstream.Last("/")!.Json!["inputs"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) huggingface no auth unauthorized request")]
    [InlineData("/huggingface/llm/v1/chat/unauthorized", "huggingface/llm-v1-chat/requests/good.json")]
    [InlineData("/huggingface/llm/v1/completions/unauthorized", "huggingface/llm-v1-completions/requests/good.json")]
    public async Task Rejects_requests_without_the_key(string path, string request)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text(request));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Authorization header is correct, but the token seems invalid", (await ReadJsonAsync(response))["error"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) huggingface bad request")]
    [InlineData("/huggingface/llm/v1/chat/good", """{"messages":null}""")]
    [InlineData("/huggingface/llm/v1/completions/good", """{"prompt":null}""")]
    public async Task Rejects_requests_without_prompts(string path, string body)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("request body doesn't contain valid prompts", (await ReadJsonAsync(response))["error"]!["message"]!.GetValue<string>());
    }

    [Theory(DisplayName = "ai-proxy: (access) huggingface bad response")]
    [InlineData("/huggingface/llm/v1/chat/bad-response/model-loading", HttpStatusCode.ServiceUnavailable, "Model mistralai/Mistral-7B-Instruct-v0.2 is currently loading")]
    [InlineData("/huggingface/llm/v1/chat/bad-response/model-timeout", HttpStatusCode.GatewayTimeout, "Model mistralai/Mistral-7B-Instruct-v0.2 time out")]
    public async Task Passes_model_errors_through(string path, HttpStatusCode status, string error)
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text("huggingface/llm-v1-chat/requests/good.json"));

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(error, (await ReadJsonAsync(response))["error"]!.GetValue<string>());
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}

using System.Net;
using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class Llama2GeneralTests(Llama2Fixture fixture) : IClassFixture<Llama2Fixture>
{
    private const string Answer = "Is a well known font.";

    [Fact(DisplayName = "ai-proxy: (access) llama2 general runs good request in chat format")]
    public async Task Runs_a_chat_request()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/raw/llm/v1/chat/completions", AiFixtures.Text("llama2/raw/requests/good-chat.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Answer, (await ReadJsonAsync(response))["choices"]![0]!["message"]!["content"]!.GetValue<string>());
        var inputs = fixture.Upstream.Last("/raw/llm/v1/chat")!.Json!["inputs"]!.GetValue<string>();
        Assert.Equal("<s>[INST] <<SYS>> You are a video game knowledgebase. <</SYS>> What is Missingno.? [/INST] Missingno. is a weird character from a popular game. </s> <s>[INST] Why is it popular? [/INST]", inputs);
    }

    [Theory(DisplayName = "ai-proxy: (access) llama2 general runs good request in completions format")]
    [InlineData("/raw/llm/v1/completions", null)]
    [InlineData("/raw/llm/v1/completions", "Bearer llama2-key")]
    [InlineData("/raw/llm/v1/completions-no-allow-override", "Bearer llama2-key")]
    [InlineData("/raw/llm/v1/completions-no-allow-override", "Bearer wrong")]
    public async Task Runs_a_completions_request(string path, string? clientAuthorization)
    {
        var headers = clientAuthorization is null ? [] : new[] { ("Authorization", clientAuthorization) };
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, path, AiFixtures.Text("llama2/raw/requests/good-completions.json"), headers);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Answer, (await ReadJsonAsync(response))["choices"]![0]!["text"]!.GetValue<string>());
    }

    [Fact(DisplayName = "ai-proxy: (access) llama2 general runs good request in completions format with client wrong auth")]
    public async Task Rejects_a_wrong_client_key()
    {
        using var response = await AiRequests.SendAsync(fixture.Gateway.Proxy, "/raw/llm/v1/completions", AiFixtures.Text("llama2/raw/requests/good-completions.json"), ("Authorization", "Bearer wrong"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Model requires a Pro subscription.", (await ReadJsonAsync(response))["error"]!.GetValue<string>());
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response) =>
        JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
}

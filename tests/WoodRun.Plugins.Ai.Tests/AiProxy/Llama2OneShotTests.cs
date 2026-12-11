using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class Llama2OneShotTests(Llama2Fixture fixture) : IClassFixture<Llama2Fixture>
{
    private static readonly ILlmDriver _driver = new LlmServices(PluginServices.Default).Drivers.Find(LlmProviders.Llama2)!;

    [Fact(DisplayName = "ai-proxy: (access) llama2 one-shot request success")]
    public async Task Sends_a_one_shot_request()
    {
        var config = Config("/raw/llm/v1/chat", "Bearer llama2-key");

        var answer = await SendAsync(config);

        Assert.Null(answer.Error);
        Assert.Equal(200, answer.Status);
        var converted = _driver.FromFormat(answer.Body!, config.Model, config.RouteType);
        Assert.Null(converted.Error);
        AiJson.Same(JsonNode.Parse("""{"content":"Is a well known font.","role":"assistant"}"""), JsonNode.Parse(converted.Value!)!["choices"]![0]!["message"]);
    }

    [Theory(DisplayName = "ai-proxy: (access) llama2 one-shot request errors")]
    [InlineData("/raw/llm/v1/nowhere", "Bearer llama2-key", 404)]
    [InlineData("/raw/llm/v1/chat", "Bearer wrong-key", 401)]
    public async Task Reports_errors(string path, string key, int status)
    {
        var answer = await SendAsync(Config(path, key));

        Assert.NotNull(answer.Error);
        Assert.NotNull(answer.Body);
        Assert.Equal(status, answer.Status);
    }

    private static async Task<LlmSubrequestResult> SendAsync(LlmConfig config)
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"system","content":"Some system prompt"},{"role":"user","content":"Some question"}]}""")!.AsObject();
        var formatted = _driver.ToFormat(request, config.Model, LlmRouteTypes.Chat);
        Assert.Null(formatted.Error);
        Assert.NotNull(formatted.Value!.ContentType);
        var subrequest = new LlmSubrequest(CjsonText.Encode(formatted.Value.Body), config, LlmHttpOptions.Default);
        return await _driver.SubrequestAsync(subrequest, TestContext.Current.CancellationToken);
    }

    private LlmConfig Config(string path, string key) => new()
    {
        RouteType = LlmRouteTypes.Chat,
        Auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = key },
        Model = new LlmModelConfig
        {
            Name = "llama-2-7b-chat-hf",
            Provider = LlmProviders.Llama2,
            Options = new LlmModelOptions { MaxTokens = 1024, UpstreamUrl = fixture.Upstream.Url(path), Llama2Format = "raw" },
        },
    };
}

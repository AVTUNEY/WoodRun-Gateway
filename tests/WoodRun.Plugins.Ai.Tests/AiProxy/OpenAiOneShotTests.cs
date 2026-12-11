using System.Text.Json.Nodes;
using WoodRun.Core.Lua;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Plugins;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class OpenAiOneShotTests(OpenAiFixture fixture) : IClassFixture<OpenAiFixture>
{
    private static readonly ILlmDriver _driver = new LlmServices(PluginServices.Default).Drivers.Find(LlmProviders.OpenAi)!;

    [Fact(DisplayName = "ai-proxy: (access) one-shot request success")]
    public async Task Sends_a_one_shot_request()
    {
        var config = Config("/llm/v1/chat/good");

        var answer = await SendAsync(config);

        Assert.Null(answer.Error);
        Assert.Equal(200, answer.Status);
        var converted = _driver.FromFormat(answer.Body!, config.Model, config.RouteType);
        Assert.Null(converted.Error);
        AiJson.Same(JsonNode.Parse("""{"content":"The sum of 1 + 1 is 2.","role":"assistant"}"""), JsonNode.Parse(converted.Value!)!["choices"]![0]!["message"]);
    }

    [Fact(DisplayName = "ai-proxy: (access) one-shot request 404")]
    public async Task Reports_a_missing_endpoint()
    {
        var answer = await SendAsync(Config("/llm/v1/chat/nowhere"));

        Assert.NotNull(answer.Error);
        Assert.NotNull(answer.Body);
        Assert.Equal(404, answer.Status);
    }

    private static async Task<LlmSubrequestResult> SendAsync(LlmConfig config)
    {
        var request = JsonNode.Parse("""{"messages":[{"role":"system","content":"Some system prompt"},{"role":"user","content":"Some question"}]}""")!.AsObject();
        var formatted = _driver.ToFormat(request, config.Model, LlmRouteTypes.Chat);
        var subrequest = new LlmSubrequest(CjsonText.Encode(formatted.Value!.Body), config, LlmHttpOptions.Default);
        return await _driver.SubrequestAsync(subrequest, TestContext.Current.CancellationToken);
    }

    private LlmConfig Config(string path) => new()
    {
        RouteType = LlmRouteTypes.Chat,
        Auth = new LlmAuthConfig { HeaderName = "Authorization", HeaderValue = "Bearer openai-key" },
        Model = new LlmModelConfig
        {
            Name = "gpt-3.5-turbo",
            Provider = LlmProviders.OpenAi,
            Options = new LlmModelOptions { MaxTokens = 1024, UpstreamUrl = fixture.Upstream.Url(path) },
        },
    };
}

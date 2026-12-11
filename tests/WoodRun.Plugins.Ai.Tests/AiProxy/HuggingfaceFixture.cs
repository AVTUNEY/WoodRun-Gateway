using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiProxy;

public sealed class HuggingfaceFixture : IAsyncLifetime
{
    private const string Chat = "llm/v1/chat";
    private const string Completions = "llm/v1/completions";
    private const string GoodAuth = """{"header_name":"Authorization","header_value":"Bearer huggingface-key"}""";
    private const string WrongAuth = """{"header_name":"api-key","header_value":"wrong-key"}""";
    private const string KeyAuth = """{"header_name":"api-key","header_value":"huggingface-key"}""";

    private FakeOpenAi? _upstream;
    private AiGateway? _gateway;

    internal FakeOpenAi Upstream => _upstream!;

    internal AiGateway Gateway => _gateway!;

    public async ValueTask InitializeAsync()
    {
        _upstream = await FakeOpenAi.StartAsync(HuggingfaceFakeRoutes.ReplyAsync);
        var root = _upstream.Url("");
        _gateway = await AiGateway.StartAsync(AiConfig.Declarative(
            AiConfig.Route("/huggingface/llm/v1/chat/good", AiConfig.AiProxy(AiConfig.Plugin(Chat, GoodAuth, Model(root, waitForModel: true)))),
            AiConfig.Route("/huggingface/llm/v1/completions/good", AiConfig.AiProxy(AiConfig.Plugin(Completions, GoodAuth, Model(root, waitForModel: true)))),
            AiConfig.Route("/huggingface/llm/v1/chat/unauthorized", AiConfig.AiProxy(AiConfig.Plugin(Chat, WrongAuth, Model(root, waitForModel: true)))),
            AiConfig.Route("/huggingface/llm/v1/completions/unauthorized", AiConfig.AiProxy(AiConfig.Plugin(Completions, WrongAuth, Model(root, waitForModel: true)))),
            AiConfig.Route("/huggingface/llm/v1/chat/bad-response/model-loading", AiConfig.AiProxy(AiConfig.Plugin(Chat, KeyAuth, Model(_upstream.Url("/model-loading"), waitForModel: false)))),
            AiConfig.Route("/huggingface/llm/v1/chat/bad-response/model-timeout", AiConfig.AiProxy(AiConfig.Plugin(Chat, KeyAuth, Model(_upstream.Url("/model-timeout"), waitForModel: false))))));
    }

    public async ValueTask DisposeAsync()
    {
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_upstream is not null)
        {
            await _upstream.DisposeAsync();
        }
    }

    private static string Model(string upstreamUrl, bool waitForModel) =>
        $$$"""{"name":"mistralai/Mistral-7B-Instruct-v0.2","provider":"huggingface","options":{"max_tokens":256,"temperature":1.0,"huggingface":{"use_cache":false,"wait_for_model":{{{(waitForModel ? "true" : "false")}}}},"upstream_url":"{{{upstreamUrl}}}"}}""";
}

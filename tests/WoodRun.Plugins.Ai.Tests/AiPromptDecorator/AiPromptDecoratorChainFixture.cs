using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorChainFixture : IAsyncLifetime
{
    public const string ChatPath = "/llm/v1/chat/good";

    private const string Template = """{"templates":[{"name":"cheese","template":"{\"messages\":[{\"role\":\"user\",\"content\":\"Tell me about {{cheese}}.\"}]}"}]}""";
    private const string Decorator = """{"prompts":{"prepend":[{"role":"system","content":"You run a cheese shop."}]}}""";
    private const string Guard = """{"allow_patterns":[".*cheddar.*",".*brie.*"],"deny_patterns":[".*edam.*"]}""";

    private AiEnvironment? _environment;

    internal AiEnvironment Environment => _environment!;

    public async ValueTask InitializeAsync() => _environment = await AiEnvironment.StartAsync(Config);

    public async ValueTask DisposeAsync()
    {
        if (_environment is not null)
        {
            await _environment.DisposeAsync();
        }
    }

    private static string Config(FakeOpenAi upstream) => AiConfig.Declarative(AiConfig.Route(
        "/chain",
        AiConfig.PluginEntry("ai-prompt-guard", Guard),
        AiConfig.AiProxy(AiConfig.Plugin("llm/v1/chat", AiConfig.HeaderAuth, AiConfig.Model("gpt-3.5-turbo", upstream.Url(ChatPath)))),
        AiConfig.PluginEntry("ai-prompt-decorator", Decorator),
        AiConfig.PluginEntry("ai-prompt-template", Template)));
}

using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorFixture : IAsyncLifetime
{
    private AiEnvironment? _environment;

    internal AiEnvironment Environment => _environment!;

    public async ValueTask InitializeAsync() =>
        _environment = await AiEnvironment.StartAsync(Config, new AiPromptDecoratorCtxCheckerDefinition());

    public async ValueTask DisposeAsync()
    {
        if (_environment is not null)
        {
            await _environment.DisposeAsync();
        }
    }

    private static string Config(FakeOpenAi upstream) => AiConfig.Declarative(
        AiEnvironment.EchoUrl(upstream),
        Route("/prepend", """{"prepend":[{"role":"system","content":"Prepend text 1 here."},{"role":"system","content":"Prepend text 2 here."}]}"""),
        Route("/append", """{"append":[{"role":"assistant","content":"Append text 1 here."},{"role":"user","content":"Append text 2 here."}]}"""),
        Route("/both", """{"prepend":[{"role":"system","content":"Prepend text 1 here."},{"role":"assistant","content":"Prepend text 2 here."}],"append":[{"role":"assistant","content":"Append text 3 here."},{"role":"user","content":"Append text 4 here."}]}"""));

    private static string Route(string path, string prompts) => AiConfig.Route(
        path,
        AiConfig.PluginEntry("ai-prompt-decorator", string.Concat("{\"prompts\":", prompts, "}")),
        AiConfig.PluginEntry(AiPromptDecoratorCtxCheckerDefinition.PluginName, """{"ctx_check_field":"ai_namespaced_ctx"}"""));
}

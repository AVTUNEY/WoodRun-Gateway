using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptTemplate;

public sealed class AiPromptTemplateFixture : IAsyncLifetime
{
    private const string Templates = """
        "templates":[
          {"name":"developer-chat","template":"{\"messages\":[{\"role\":\"system\",\"content\":\"You are a {{program}} expert, in {{language}} programming language.\"},{\"role\":\"user\",\"content\":\"Write me a {{program}} program.\"}]}"},
          {"name":"developer-completions","template":"{\"prompt\":\"You are a {{language}} programming expert. Make me a {{program}} program.\"}"}
        ]
        """;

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

    private static string Config(FakeOpenAi upstream) => AiConfig.Declarative(
        AiEnvironment.EchoUrl(upstream),
        AiConfig.Route("/test1", AiConfig.PluginEntry("ai-prompt-template", string.Concat("{", Templates, "}"))),
        AiConfig.Route("/test2", AiConfig.PluginEntry("ai-prompt-template", string.Concat("{\"allow_untemplated_requests\":false,", Templates, "}"))));
}

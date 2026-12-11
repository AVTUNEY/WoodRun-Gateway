using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptGuard;

public sealed class AiPromptGuardFixture : IAsyncLifetime
{
    private const string Allow = "\"allow_patterns\":[\".*cheddar.*\",\".*brie.*\"]";
    private const string Deny = "\"deny_patterns\":[\".*leicester.*\",\".*edam.*\"]";
    private const string BadRegex = "\"deny_patterns\":[\"[]\"]";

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
        Route("/permit-history", Allow, Deny, true),
        Route("/block-history", Allow, Deny, false),
        Route("/allow-only-permit-history", Allow, null, true),
        Route("/allow-only-block-history", Allow, null, false),
        Route("/deny-only-permit-history", null, Deny, true),
        Route("/deny-only-block-history", null, Deny, false),
        Route("/bad-regex-allow", null, BadRegex, false),
        Route("/bad-regex-deny", null, BadRegex, false));

    private static string Route(string path, string? allow, string? deny, bool permitHistory)
    {
        var patterns = string.Join(',', new[] { allow, deny }.OfType<string>());
        var config = string.Concat("{", patterns, ",\"allow_all_conversation_history\":", permitHistory ? "true" : "false", "}");
        return AiConfig.Route(path, AiConfig.PluginEntry("ai-prompt-guard", config));
    }
}

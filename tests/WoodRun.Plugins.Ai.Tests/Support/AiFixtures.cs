namespace WoodRun.Plugins.Ai.Tests.Support;

internal static class AiFixtures
{
    public static string Text(string relative) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", relative));

    public static string Chat(string name) => Text($"openai/llm-v1-chat/requests/{name}.json");

    public static string Completions(string name) => Text($"openai/llm-v1-completions/requests/{name}.json");
}

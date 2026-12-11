using System.Text.Json.Nodes;
using WoodRun.Plugins.Ai.AiPromptDecorator;
using WoodRun.Plugins.Ai.Tests.Support;

namespace WoodRun.Plugins.Ai.Tests.AiPromptDecorator;

public sealed class AiPromptDecoratorUnitTests
{
    private const string GeneralChat = """{"messages":[{"role":"system","content":"You are a mathematician."},{"role":"user","content":"What is 1 + 1?"},{"role":"assistant","content":"The answer is 2?"},{"role":"user","content":"Now double it."}]}""";
    private const string French = """{"role":"system","content":"Give me answers in French language."}""";
    private const string Mathematician = """{"role":"user","content":"Consider you are a mathematician."}""";
    private const string Okay = """{"role":"assistant","content":"Okay I am a mathematician. What is your maths question?"}""";
    private const string Json = """{"role":"system","content":"Give me the answer in JSON format."}""";

    private static readonly AiPromptDecoratorMessage[] _prepend = [Message("system", "Give me answers in French language."), Message("user", "Consider you are a mathematician."), Message("assistant", "Okay I am a mathematician. What is your maths question?")];
    private static readonly AiPromptDecoratorMessage[] _append = [Message("system", "Give me answers in French language."), Message("system", "Give me the answer in JSON format.")];

    [Fact(DisplayName = "ai-prompt-decorator: (unit) chat v1 operations adds messages to the start of the array")]
    public void Prepends_messages()
    {
        var decorated = DecoratePromptFilter.Execute(Request(), new AiPromptDecoratorPrompts { Prepend = _prepend });

        AiJson.Same(Expected([French, Mathematician, Okay], []), decorated);
    }

    [Fact(DisplayName = "ai-prompt-decorator: (unit) chat v1 operations adds messages to the end of the array")]
    public void Appends_messages()
    {
        var decorated = DecoratePromptFilter.Execute(Request(), new AiPromptDecoratorPrompts { Append = _append });

        AiJson.Same(Expected([], [French, Json]), decorated);
    }

    [Fact(DisplayName = "ai-prompt-decorator: (unit) chat v1 operations adds messages to the start and the end of the array")]
    public void Prepends_and_appends_messages()
    {
        var decorated = DecoratePromptFilter.Execute(Request(), new AiPromptDecoratorPrompts { Prepend = _prepend, Append = _append });

        AiJson.Same(Expected([French, Mathematician, Okay], [French, Json]), decorated);
    }

    private static JsonObject Request() => JsonNode.Parse(GeneralChat)!.AsObject();

    private static JsonObject Expected(string[] prepend, string[] append)
    {
        var expected = Request();
        var messages = expected["messages"]!.AsArray();
        for (var index = 0; index < prepend.Length; index++)
        {
            messages.Insert(index, JsonNode.Parse(prepend[index]));
        }

        foreach (var message in append)
        {
            messages.Add(JsonNode.Parse(message));
        }

        return expected;
    }

    private static AiPromptDecoratorMessage Message(string role, string content) => new() { Role = role, Content = content };
}

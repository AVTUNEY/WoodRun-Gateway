namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal sealed record AiPromptDecoratorPrompts
{
    public IReadOnlyList<AiPromptDecoratorMessage>? Prepend { get; init; }

    public IReadOnlyList<AiPromptDecoratorMessage>? Append { get; init; }
}

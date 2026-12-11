namespace WoodRun.Plugins.Ai.AiPromptDecorator;

internal sealed record AiPromptDecoratorMessage
{
    public string Role { get; init; } = AiPromptDecoratorSchema.SystemRole;

    public string Content { get; init; } = "";
}

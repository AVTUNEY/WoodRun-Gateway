namespace WoodRun.Plugins.Ai.AiPromptTemplate;

internal sealed record AiPromptTemplateEntry
{
    public string Name { get; init; } = "";

    public string Template { get; init; } = "";
}

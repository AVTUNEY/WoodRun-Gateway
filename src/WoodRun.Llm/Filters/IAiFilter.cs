namespace WoodRun.Llm.Filters;

public interface IAiFilter
{
    string Name { get; }

    AiStage Stage { get; }
}

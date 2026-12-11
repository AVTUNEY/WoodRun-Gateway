namespace WoodRun.Llm.Filters;

public sealed class AiPipeline
{
    private readonly IAiFilter[][] _stages;

    internal AiPipeline(string pluginName, IAiFilter[][] stages)
    {
        PluginName = pluginName;
        _stages = stages;
    }

    public string PluginName { get; }

    public bool Has(AiStage stage) => _stages[(int)stage].Length > 0;

    public IReadOnlyList<IAiFilter> Filters(AiStage stage) => _stages[(int)stage];

    internal IAiFilter[] StageFilters(AiStage stage) => _stages[(int)stage];
}

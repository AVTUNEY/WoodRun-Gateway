namespace WoodRun.Llm.Filters;

public sealed class AiPipelineBuilder(string pluginName)
{
    private readonly List<IAiFilter>[] _stages = [.. Enum.GetValues<AiStage>().Select(static _ => new List<IAiFilter>())];

    public AiPipelineBuilder Enable(IAiFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        if (string.IsNullOrEmpty(filter.Name))
        {
            throw new ArgumentException("expected a filter with a 'NAME' property", nameof(filter));
        }

        var expectsRequestFilter = IsRequestStage(filter.Stage);
        if (expectsRequestFilter ? filter is not IAiRequestFilter : filter is not IAiResponseFilter)
        {
            throw new ArgumentException(string.Concat("filter '", filter.Name, "' does not implement the interface of stage ", filter.Stage.ToString()), nameof(filter));
        }

        _stages[(int)filter.Stage].Add(filter);
        return this;
    }

    public AiPipeline Build() => new(pluginName, [.. _stages.Select(static stage => stage.ToArray())]);

    public static bool IsRequestStage(AiStage stage) => stage is AiStage.RequestIntrospection or AiStage.RequestTransformation;
}

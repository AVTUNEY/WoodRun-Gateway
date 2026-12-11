namespace WoodRun.Llm.Filters;

public interface IAiRequestFilter : IAiFilter
{
    ValueTask<AiFilterResult> RunAsync(AiFilterContext context);
}

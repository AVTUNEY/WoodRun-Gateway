namespace WoodRun.Llm.Filters;

public interface IAiResponseFilter : IAiFilter
{
    AiFilterResult Run(AiFilterContext context);
}

using WoodRun.Llm.Filters;
namespace WoodRun.Llm.SharedFilters;

public sealed class EnableBufferingFilter : IAiRequestFilter
{
    public const string FilterName = "enable-buffering";

    public static EnableBufferingFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestIntrospection;

    public ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.State.StreamMode != true)
        {
            context.Plugin.ServiceRequest.EnableBuffering();
        }

        return ValueTask.FromResult(AiFilterResult.Ok);
    }
}

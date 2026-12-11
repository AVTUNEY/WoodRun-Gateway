using WoodRun.Llm.Filters;

namespace WoodRun.Llm.Tests.Filters;

internal sealed class RecordingFilter(string name, AiStage stage, List<string> journal, string? error = null) : IAiRequestFilter, IAiResponseFilter
{
    public string Name => name;

    public AiStage Stage => stage;

    public ValueTask<AiFilterResult> RunAsync(AiFilterContext context) => ValueTask.FromResult(Run(context));

    public AiFilterResult Run(AiFilterContext context)
    {
        journal.Add(name);
        return error is null ? AiFilterResult.Ok : AiFilterResult.Fail(error);
    }
}

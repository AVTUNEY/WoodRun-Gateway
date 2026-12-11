using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai.AiPromptGuard;

internal sealed class GuardPromptFilter(AiPromptGuardRules rules) : IAiRequestFilter
{
    public const string FilterName = "guard-prompt";

    private const int BadRequest = 400;
    private const int InternalError = 500;
    private const string HiddenReason = "bad request";

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var verdict = rules.Check(context.State.RequestBody ?? []);
        switch (verdict.Outcome)
        {
            case AiPromptGuardOutcome.Rejected:
                AiPluginLog.Debug(context.Services.Logger, verdict.Message!);
                AiExit.Bail(context, BadRequest, HiddenReason);
                break;
            case AiPromptGuardOutcome.BadPattern:
                AiPluginLog.BadPattern(context.Services.Logger, verdict.Pattern!.Source, verdict.Message!);
                context.Plugin.Response.Exit(InternalError);
                break;
            case AiPromptGuardOutcome.Failed:
                return ValueTask.FromResult(AiFilterResult.Fail(verdict.Message!));
        }

        return ValueTask.FromResult(AiFilterResult.Ok);
    }
}

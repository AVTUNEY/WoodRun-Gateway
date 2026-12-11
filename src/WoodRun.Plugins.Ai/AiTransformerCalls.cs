using System.Text;
using WoodRun.Llm;
using WoodRun.Llm.Client;
using WoodRun.Llm.Filters;

namespace WoodRun.Plugins.Ai;

internal static class AiTransformerCalls
{
    private const int InternalError = 500;
    private const string FailedBeforeProxying = "LLM request failed before proxying";
    private const string RegexFailure = "failed regex matching ai response: ";

    public static LlmClient? CreateClient(AiFilterContext context, AiTransformerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(settings);
        if (context.Identity.Error is { } identityError)
        {
            AiPluginLog.IdentityFailed(context.Services.Logger, settings.Llm.Model.Provider, identityError);
            context.Plugin.Response.Exit(InternalError, FailedBeforeProxying);
            return null;
        }

        var options = new LlmClientOptions(context.Config.PluginName, context.Config.PluginId)
        {
            Http = settings.Http,
            Identity = context.Identity.Identity,
        };
        var created = LlmClient.Create(settings.Llm, context.Services, options);
        if (!created.IsSuccess)
        {
            InternalServerError(context, created.Error!);
            return null;
        }

        return created.Value;
    }

    public static async ValueTask<LlmResult<string>> IntrospectAsync(AiFilterContext context, LlmClient client, AiTransformerSettings settings, byte[]? body)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(settings);
        var request = body is null ? "" : Encoding.UTF8.GetString(body);
        var result = await client.IntrospectBodyAsync(context.Plugin, request, settings.Prompt, settings.ExtractPattern);
        return result.IsSuccess && settings.ExtractPatternError is { } patternError
            ? LlmResults.Fail<string>(RegexFailure + patternError)
            : result;
    }

    public static void InternalServerError(AiFilterContext context, string message)
    {
        ArgumentNullException.ThrowIfNull(context);
        AiPluginLog.Error(context.Services.Logger, message);
        context.Plugin.Response.ExitJson(InternalError, AiExit.ErrorBody(message));
    }
}

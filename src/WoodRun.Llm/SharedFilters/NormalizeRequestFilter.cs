using System.Text.Json.Nodes;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Requests;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

public sealed class NormalizeRequestFilter : IAiRequestFilter
{
    public const string FilterName = "normalize-request";

    private const int BadRequest = 400;
    private const int InternalError = 500;
    private const double StreamingTokenFactor = 1.8;
    private const double TokenFactor = 1.0;
    private const string MissingModel = "conf.model missing from plugin configuration";

    public static NormalizeRequestFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public async ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Config.Llm is not { } llm)
        {
            return AiFilterResult.Fail(MissingModel);
        }

        var merged = LlmModelTemplates.Resolve(llm.Model, new PluginRequestValues(context.Plugin));
        if (!merged.IsSuccess)
        {
            return Bail(context, BadRequest, merged.Error);
        }

        var state = context.State;
        var original = state.RequestBody ?? [];
        if (RequestModelResolution.ValidatePrompts(state, original, llm.RouteType) is { } invalid)
        {
            return Bail(context, BadRequest, invalid);
        }

        var request = (JsonObject)original.DeepClone();
        state.SetRequestBody(request, FilterName);
        var model = RequestModelResolution.Resolve(merged.Value!, request, llm.RouteType);
        if (!model.IsSuccess)
        {
            return Bail(context, BadRequest, model.Error);
        }

        state.Model = model.Value;
        state.RouteType = llm.RouteType;
        return await TransformAsync(context, llm, model.Value!, request);
    }

    private static async ValueTask<AiFilterResult> TransformAsync(AiFilterContext context, LlmConfig llm, LlmModelConfig model, JsonObject request)
    {
        var compatibility = LlmRequestFormats.CheckCompatible(request, llm.RouteType);
        if (!context.State.MultipartRequest && compatibility is not null)
        {
            return Bail(context, BadRequest, compatibility);
        }

        if (RequestModelResolution.DecideStreaming(context, request) is { } streamingError)
        {
            return Bail(context, BadRequest, streamingError);
        }

        if (context.Services.Drivers.Find(llm.Model.Provider) is not { } driver)
        {
            return AiFilterResult.Fail(LlmDriverRegistry.MissingDriver(llm.Model.Provider));
        }

        var driverContext = new LlmRequestContext(context.Plugin, llm, model) { StreamMode = context.State.StreamMode == true, LlmFormat = context.Config.LlmFormat };
        if (driver.PreRequest(driverContext, request) is { } preRequestError)
        {
            return Bail(context, BadRequest, preRequestError);
        }

        var (badRequest, failure) = UpstreamBodies.Write(context, driver, llm, model, request);
        if (badRequest is not null)
        {
            return Bail(context, BadRequest, badRequest);
        }

        if (failure is not null)
        {
            return AiFilterResult.Fail(failure);
        }

        return await ConfigureAsync(context, driver, driverContext, request);
    }

    private static async ValueTask<AiFilterResult> ConfigureAsync(AiFilterContext context, ILlmDriver driver, LlmRequestContext driverContext, JsonObject request)
    {
        if (!driver.StreamingHasTokenCounts)
        {
            var factor = context.State.StreamMode == true ? StreamingTokenFactor : TokenFactor;
            var tokens = LlmTokenEstimator.CalculateCost(request, factor);
            if (!tokens.IsSuccess)
            {
                AiLog.Error(context.Services.Logger, "unable to estimate request token cost: " + tokens.Error);
                return Bail(context, InternalError, null);
            }

            context.State.Metrics.Set(AiMetric.PromptTokens, tokens.Value);
        }

        if (context.Identity.Error is { } identityError)
        {
            AiLog.Error(context.Services.Logger, string.Concat("error authenticating with ", driver.Provider, " using native provider auth, ", identityError));
            return Bail(context, InternalError, "LLM request failed before proxying");
        }

        var configured = new LlmRequestContext(driverContext.Plugin, driverContext.Config, driverContext.Model)
        {
            StreamMode = driverContext.StreamMode,
            LlmFormat = driverContext.LlmFormat,
            Identity = context.Identity.Identity,
            UpstreamBody = context.State.UpstreamBody ?? context.State.RawRequestBody ?? [],
        };
        if (await driver.ConfigureRequestAsync(configured) is { } configureError)
        {
            AiLog.Error(context.Services.Logger, "failed to configure request for AI service: " + configureError);
            return Bail(context, InternalError, null);
        }

        return AiFilterResult.Ok;
    }

    private static AiFilterResult Bail(AiFilterContext context, int status, string? message)
    {
        AiExit.Bail(context, status, message);
        return AiFilterResult.Ok;
    }
}

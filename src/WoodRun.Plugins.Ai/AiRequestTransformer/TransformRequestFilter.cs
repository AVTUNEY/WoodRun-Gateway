using System.Text;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;

namespace WoodRun.Plugins.Ai.AiRequestTransformer;

internal sealed class TransformRequestFilter(AiTransformerSettings settings) : IAiRequestFilter
{
    public const string FilterName = "ai-request-transformer-transform-request";

    private const int BadRequest = 400;

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public async ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (AiTransformerCalls.CreateClient(context, settings) is not { } client)
        {
            return AiFilterResult.Ok;
        }

        var body = await AiRequestBodies.GetRawBodyAsync(context.Plugin, settings.MaxRequestBodySize);
        var transformed = await AiTransformerCalls.IntrospectAsync(context, client, settings, body);
        if (!transformed.IsSuccess)
        {
            AiExit.Bail(context, BadRequest, transformed.Error);
            return AiFilterResult.Ok;
        }

        context.Plugin.ServiceRequest.SetRawBody(Encoding.UTF8.GetBytes(transformed.Value!));
        context.State.RequestTransformed = true;
        return AiFilterResult.Ok;
    }
}

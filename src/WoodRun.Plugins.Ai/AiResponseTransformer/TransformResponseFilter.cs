using System.Text;
using WoodRun.Llm.Client;
using WoodRun.Llm.Filters;
using WoodRun.Llm.SharedFilters;
using WoodRun.Llm.Streaming;

namespace WoodRun.Plugins.Ai.AiResponseTransformer;

internal sealed class TransformResponseFilter(AiTransformerSettings settings, bool parseInstructions) : IAiRequestFilter
{
    public const string FilterName = "ai-response-transformer-transform-response";

    private const int BadRequest = 400;
    private const string NoService = "no service to send the one-shot request to";
    private const string ConnectFailed = "failed to connect to upstream: ";
    private const string SubrequestFailed = "subrequest failed: ";

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestTransformation;

    public async ValueTask<AiFilterResult> RunAsync(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (AiTransformerCalls.CreateClient(context, settings) is not { } client)
        {
            return AiFilterResult.Ok;
        }

        var exchange = await SendUpstreamAsync(context);
        if (exchange is null)
        {
            return AiFilterResult.Fail(NoService);
        }

        if (exchange.Error is { } error)
        {
            AiTransformerCalls.InternalServerError(context, (exchange.ConnectFailed ? ConnectFailed : SubrequestFailed) + error);
            return AiFilterResult.Ok;
        }

        var transformed = await AiTransformerCalls.IntrospectAsync(context, client, settings, Body(exchange));
        if (!transformed.IsSuccess)
        {
            AiExit.Bail(context, BadRequest, transformed.Error);
            return AiFilterResult.Ok;
        }

        var headers = AiResponseTransformerHeaders.FromUpstream(exchange);
        return parseInstructions
            ? AiResponseTransformerReply.SendInstructions(context, transformed.Value!, headers, FilterName)
            : AiResponseTransformerReply.Send(context, transformed.Value!, headers, exchange.Status, FilterName);
    }

    private async ValueTask<LlmHttpExchange?> SendUpstreamAsync(AiFilterContext context)
    {
        var body = await AiRequestBodies.GetRawBodyAsync(context.Plugin, settings.MaxRequestBodySize);
        using var request = AiResponseTransformerUpstream.Build(context.Plugin, body);
        if (request is null)
        {
            return null;
        }

        return await context.Services.Http.ExchangeAsync(request, settings.Http, context.Plugin.Http.RequestAborted);
    }

    private static byte[] Body(LlmHttpExchange exchange)
    {
        if (!AiResponseTransformerHeaders.IsGzip(exchange))
        {
            return exchange.Body;
        }

        return LlmGzip.TryInflate(exchange.Body, out var inflated) ? inflated : [];
    }
}

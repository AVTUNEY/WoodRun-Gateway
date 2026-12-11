using System.Globalization;
using WoodRun.Llm.Analytics;
using WoodRun.Llm.Filters;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.SharedFilters;

public sealed class NormalizeJsonResponseFilter : IAiResponseFilter
{
    public const string FilterName = "normalize-json-response";
    public const string ModelHeader = "X-WoodRun-LLM-Model";
    public const string DebugHeader = "WoodRun-Debug";

    private const int Success = 200;
    private const string ContentLengthHeader = "Content-Length";
    private const string MissingModelName = "model name is missing";

    public static NormalizeJsonResponseFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.ResponseTransformation;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var plugin = context.Plugin;
        var state = context.State;
        if (plugin.Response.Source != ResponseSource.Service || plugin.ServiceResponse.Status != Success
            || state.RequestTransformed || state.ResponseTransformed || context.Config.Llm is not { } llm)
        {
            return AiFilterResult.Ok;
        }

        if (plugin.Request.GetHeader(DebugHeader) is not null || context.Config.ModelNameHeader)
        {
            if (state.ModelInUse.Name is not { } name)
            {
                return AiFilterResult.Fail(MissingModelName);
            }

            plugin.Response.SetHeader(ModelHeader, string.Concat(llm.Model.Provider, "/", name));
        }

        if (state.PreserveMode == true)
        {
            return AiFilterResult.Ok;
        }

        var bodyLength = state.StreamMode == true ? 0 : JsonResponseTransformation.Transform(context, llm);
        LlmCost.Record(state.Metrics, llm.Model.Options);
        if (state.AcceptGzip != true && state.StreamMode != true)
        {
            plugin.Response.SetHeader(ContentLengthHeader, bodyLength.ToString(CultureInfo.InvariantCulture));
        }

        return AiFilterResult.Ok;
    }
}

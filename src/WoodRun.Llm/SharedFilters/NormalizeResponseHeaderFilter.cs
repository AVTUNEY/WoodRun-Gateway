using WoodRun.Llm.Filters;
using WoodRun.Llm.Streaming;
using WoodRun.Pdk.Context;

namespace WoodRun.Llm.SharedFilters;

public sealed class NormalizeResponseHeaderFilter : IAiResponseFilter
{
    public const string FilterName = "normalize-response-header";

    private const string ContentTypeHeader = "Content-Type";
    private const string ContentEncodingHeader = "Content-Encoding";
    private const string ContentLengthHeader = "Content-Length";
    private const string GzipEncoding = "gzip";

    public static NormalizeResponseHeaderFilter Instance { get; } = new();

    public string Name => FilterName;

    public AiStage Stage => AiStage.RequestPostProcessing;

    public AiFilterResult Run(AiFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var state = context.State;
        var response = context.Plugin.Response;
        if (response.Source == ResponseSource.Service)
        {
            if (state.StreamMode == true)
            {
                state.StreamContentType = context.Plugin.ServiceResponse.GetHeader(ContentTypeHeader);
                response.SetHeader(ContentTypeHeader, LlmStreamContentTypes.EventStream);
            }
            else if (state.AcceptGzip == true)
            {
                response.ClearHeader(ContentLengthHeader);
                response.SetHeader(ContentEncodingHeader, GzipEncoding);
            }
            else
            {
                response.ClearHeader(ContentEncodingHeader);
            }
        }
        else if (!state.ResponseBodySent)
        {
            response.ClearHeader(ContentEncodingHeader);
        }

        return AiFilterResult.Ok;
    }
}

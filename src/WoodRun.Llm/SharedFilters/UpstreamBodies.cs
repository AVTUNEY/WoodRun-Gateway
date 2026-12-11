using System.Text.Json.Nodes;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Requests;

namespace WoodRun.Llm.SharedFilters;

internal static class UpstreamBodies
{
    private const string ContentTypeHeader = "Content-Type";
    private const string JsonContentType = "application/json";
    private const string MissingBody = "args must be a table";

    public static (string? BadRequest, string? Failure) Write(AiFilterContext context, ILlmDriver driver, LlmConfig llm, LlmModelConfig model, JsonObject request)
    {
        if (context.State.FormatAdapter is not null)
        {
            return (null, null);
        }

        var preserve = llm.RouteType == LlmRouteTypes.Preserve;
        LlmProviderRequest? provider = null;
        if (!preserve && !context.State.MultipartRequest)
        {
            var formatted = driver.ToFormat(request, model, llm.RouteType);
            if (!formatted.IsSuccess)
            {
                return (formatted.Error, null);
            }

            provider = formatted.Value;
        }

        LlmAuthInjection.ApplyBody(request, llm.Auth);
        if (preserve)
        {
            return (null, null);
        }

        if (provider is null)
        {
            return (null, MissingBody);
        }

        SetBody(context, provider);
        return (null, null);
    }

    private static void SetBody(AiFilterContext context, LlmProviderRequest provider)
    {
        var service = context.Plugin.ServiceRequest;
        var (body, mime) = RequestBodyWriter.Encode(provider.Body, provider.ContentType ?? JsonContentType);
        service.SetRawBody(body);
        service.SetHeader(ContentTypeHeader, mime);
        context.State.UpstreamBody = body;
    }
}

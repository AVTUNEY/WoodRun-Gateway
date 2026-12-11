using System.Text;
using WoodRun.Core.Lua;
using WoodRun.Llm.Drivers;
using WoodRun.Llm.Filters;
using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.SharedFilters;

internal static class JsonResponseTransformation
{
    private const int InternalError = 500;
    private const string NoBody = "no response body found when transforming response";

    public static int Transform(AiFilterContext context, LlmConfig llm)
    {
        var state = context.State;
        var driver = context.Services.Drivers.Find(llm.Model.Provider);
        driver?.PostRequest(context.Plugin);

        var body = state.ResponseBody;
        var error = body is null ? NoBody : driver is null ? LlmDriverRegistry.MissingDriver(llm.Model.Provider) : null;
        if (body is not null && driver is not null && llm.RouteType != LlmRouteTypes.Preserve && state.FormatAdapter is null)
        {
            var formatted = driver.FromFormat(Encoding.UTF8.GetString(body), state.ModelInUse, llm.RouteType, state.ExecutedFilters);
            error = formatted.Error;
            body = formatted.Value is { } text ? Encoding.UTF8.GetBytes(text) : null;
            if (error is not null)
            {
                AiLog.Error(context.Services.Logger, "issue when transforming the response body for analytics: " + error);
            }
        }

        if (error is not null)
        {
            var response = context.Plugin.Response;
            response.Status = InternalError;
            body = Encoding.UTF8.GetBytes(CjsonText.Encode(Filters.AiExit.ErrorBody(error)));
        }

        var parsed = ResponseUsage.TryParse(body, out var decodeError);
        if (decodeError is not null)
        {
            AiLog.Warning(context.Services.Logger, "failed to decode response body for usage introspection: " + decodeError);
        }

        ResponseUsage.Record(state.Metrics, parsed);
        state.SetResponseBody(body, NormalizeJsonResponseFilter.FilterName);
        return body!.Length;
    }
}

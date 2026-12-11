using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Llm.Drivers;

public static class LlmAuthInjection
{
    public static void ApplyHeaderAndQuery(PluginContext context, LlmAuthConfig? auth)
    {
        ArgumentNullException.ThrowIfNull(context);
        ApplyHeader(context, auth);
        if (auth?.ParamLocation != LlmAuthConfig.QueryLocation)
        {
            return;
        }

        var query = LuaArgs.ToJson(context.Request.GetQuery());
        if (ApplyQueryParam(query, auth))
        {
            context.ServiceRequest.SetRawQuery(RequestBodyWriter.FormArgs(query));
        }
    }

    public static void ApplyHeader(PluginContext context, LlmAuthConfig? auth)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (auth?.HeaderName is { } headerName && auth.HeaderValue is { } headerValue
            && (context.Request.GetHeader(headerName) is null || !auth.AllowOverride))
        {
            context.ServiceRequest.SetHeader(headerName, headerValue);
        }
    }

    public static bool ApplyQueryParam(JsonObject query, LlmAuthConfig? auth)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (auth?.ParamName is not { } paramName || auth.ParamValue is not { } paramValue || auth.ParamLocation != LlmAuthConfig.QueryLocation)
        {
            return false;
        }

        if (query.ContainsKey(paramName) && auth.AllowOverride)
        {
            return false;
        }

        query[paramName] = paramValue;
        return true;
    }

    public static void ApplyBody(JsonObject? request, LlmAuthConfig? auth)
    {
        if (request is null || auth?.ParamName is not { } paramName || auth.ParamValue is not { } paramValue
            || auth.ParamLocation != LlmAuthConfig.BodyLocation)
        {
            return;
        }

        if (!request.ContainsKey(paramName) || !auth.AllowOverride)
        {
            request[paramName] = paramValue;
        }
    }
}

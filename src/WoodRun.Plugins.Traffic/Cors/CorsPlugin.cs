using WoodRun.Core.Lua;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;
using WoodRun.Pdk.Responses;

namespace WoodRun.Plugins.Traffic.Cors;

internal sealed class CorsPlugin(CorsConfig config) : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    private const string Options = "OPTIONS";
    private const string True = "true";
    private const string DefaultMethods = "GET,HEAD,PUT,PATCH,POST,DELETE,OPTIONS,TRACE,CONNECT";

    private static readonly object _skipResponseHeaders = new();

    private readonly CorsOrigins _origins = new(config.Origins);
    private readonly string? _allowHeaders = config.Headers is { Count: > 0 } headers ? string.Join(',', headers) : null;
    private readonly string? _exposeHeaders = config.ExposedHeaders is { Count: > 0 } exposed ? string.Join(',', exposed) : null;
    private readonly string _methods = config.Methods is { } methods ? string.Join(',', methods) : DefaultMethods;
    private readonly string? _maxAge = config.MaxAge is { } maxAge ? LuaNumberText.Format(maxAge) : null;

    public ValueTask AccessAsync(PluginContext context)
    {
        var origin = context.Request.GetHeader("Origin");
        if (context.Request.Method != Options || string.IsNullOrEmpty(origin) || context.Request.GetHeader("Access-Control-Request-Method") is null)
        {
            return ValueTask.CompletedTask;
        }

        context.SetPluginState(this, _skipResponseHeaders);
        if (config.PreflightContinue)
        {
            return ValueTask.CompletedTask;
        }

        var response = context.Response;
        ConfigureCredentials(response, _origins.Configure(response, headerFilter: false, origin), headerFilter: false, origin);
        SetAllowHeaders(context);
        response.SetHeader("Access-Control-Allow-Methods", _methods);
        if (_maxAge is not null)
        {
            response.SetHeader("Access-Control-Max-Age", _maxAge);
        }

        if (config.PrivateNetwork && context.Request.GetHeader("Access-Control-Request-Private-Network") == True)
        {
            response.SetHeader("Access-Control-Allow-Private-Network", True);
        }

        response.Exit(200);
        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        if (context.GetPluginState<object>(this) is not null)
        {
            return;
        }

        var origin = context.Request.GetHeader("origin");
        if (string.IsNullOrEmpty(origin) && !config.AllowOriginAbsent)
        {
            return;
        }

        var response = context.Response;
        ConfigureCredentials(response, _origins.Configure(response, headerFilter: true, origin), headerFilter: true, origin);
        if (_exposeHeaders is not null)
        {
            response.SetHeader("Access-Control-Expose-Headers", _exposeHeaders);
        }
    }

    private void ConfigureCredentials(ClientResponse response, bool allowAll, bool headerFilter, string? origin)
    {
        if (!config.Credentials)
        {
            return;
        }

        if (!allowAll)
        {
            response.SetHeader("Access-Control-Allow-Credentials", True);
            return;
        }

        if (!string.IsNullOrEmpty(origin))
        {
            CorsOrigins.AddVary(response, headerFilter);
            response.SetHeader(CorsOrigins.AllowOrigin, origin);
            response.SetHeader("Access-Control-Allow-Credentials", True);
        }
    }

    private void SetAllowHeaders(PluginContext context)
    {
        if (_allowHeaders is not null)
        {
            context.Response.SetHeader("Access-Control-Allow-Headers", _allowHeaders);
            return;
        }

        if (context.Request.GetHeader("Access-Control-Request-Headers") is { } requested)
        {
            context.Response.SetHeader("Access-Control-Allow-Headers", requested);
            return;
        }

        context.Response.ClearHeader("Access-Control-Allow-Headers");
    }
}

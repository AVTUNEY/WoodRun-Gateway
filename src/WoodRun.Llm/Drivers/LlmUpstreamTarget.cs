using WoodRun.Llm.Schemas;

namespace WoodRun.Llm.Drivers;

public static class LlmUpstreamTarget
{
    private const int DefaultPort = 443;

    public static LlmUrl Resolve(LlmRequestContext context, string defaultBaseUrl, string? operationPath)
    {
        ArgumentNullException.ThrowIfNull(context);
        var options = context.Model.Options;
        if (options?.UpstreamUrl is { } upstreamUrl)
        {
            return LlmUrl.Parse(upstreamUrl);
        }

        var parsed = LlmUrl.Parse(defaultBaseUrl);
        return parsed with { Path = options?.UpstreamPath ?? operationPath ?? "/" };
    }

    public static LlmUrl OverrideForPreserve(LlmRequestContext context, LlmUrl url)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(url);
        if (context.Config.RouteType != LlmRouteTypes.Preserve || context.Model.Options?.UpstreamPath is not null)
        {
            return url;
        }

        return url with { Path = context.Plugin.Request.Path };
    }

    public static void Apply(LlmRequestContext context, LlmUrl url)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(url);
        var service = context.Plugin.ServiceRequest;
        service.SetPath(string.Concat("/", (url.Path ?? "/").TrimStart('/')));
        service.SetScheme(url.Scheme);
        service.SetTarget(url.Host, url.Port ?? DefaultPort);
    }
}

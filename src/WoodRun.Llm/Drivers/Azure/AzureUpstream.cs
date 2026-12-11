using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Requests;

namespace WoodRun.Llm.Drivers.Azure;

internal static class AzureUpstream
{
    public const string ApiVersionArgument = "api-version";

    private const string MissingValue = "nil";
    private const string RootPath = "/";

    private static readonly CompositeFormat _baseUrlFormat = CompositeFormat.Parse(LlmUpstreamUrls.Format(LlmProviders.Azure)!);

    public static LlmUrl Resolve(LlmRequestContext context)
    {
        var options = context.Model.Options;
        if (options?.UpstreamUrl is { } upstreamUrl)
        {
            return LlmUrl.Parse(upstreamUrl);
        }

        var path = options?.UpstreamPath ?? LlmUpstreamUrls.Operation(LlmProviders.Azure, context.Config.RouteType)?.Path ?? RootPath;
        return LlmUrl.Parse(string.Concat(BaseUrl(options), path));
    }

    public static void ApplyQuery(LlmRequestContext context)
    {
        var plugin = context.Plugin;
        var query = LuaArgs.ToJson(plugin.Request.GetQuery());
        var clientVersion = query[ApiVersionArgument] is JsonArray versions ? versions[0] : query[ApiVersionArgument];
        if (clientVersion is not null)
        {
            query[ApiVersionArgument] = clientVersion.DeepClone();
        }
        else if (context.Model.Options?.AzureApiVersion is { } apiVersion)
        {
            query[ApiVersionArgument] = apiVersion;
        }

        LlmAuthInjection.ApplyQueryParam(query, context.Config.Auth);
        plugin.ServiceRequest.SetRawQuery(RequestBodyWriter.FormArgs(query));
    }

    public static string SubrequestUrl(LlmConfig config)
    {
        var options = config.Model.Options;
        if (options?.UpstreamUrl is { } upstreamUrl)
        {
            return upstreamUrl;
        }

        var path = options?.UpstreamPath ?? LlmUpstreamUrls.Operation(LlmProviders.Azure, config.RouteType)?.Path;
        return string.Concat(BaseUrl(options), path, "?", ApiVersionArgument, "=", options?.AzureApiVersion ?? MissingValue);
    }

    private static string BaseUrl(LlmModelOptions? options) => string.Format(
        CultureInfo.InvariantCulture,
        _baseUrlFormat,
        options?.AzureInstance ?? MissingValue,
        options?.AzureDeploymentId ?? MissingValue);
}

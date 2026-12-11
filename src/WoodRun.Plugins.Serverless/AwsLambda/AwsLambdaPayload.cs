using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaPayload
{
    private const string ContentTypeHeader = "content-type";
    private const string ContentTypeError = "content type";

    private static readonly HashSet<string> _rawContentTypes = new(StringComparer.Ordinal)
    {
        "text/plain", "text/html", "application/xml", "text/xml", "application/soap+xml",
    };

    public static async ValueTask<string> BuildAsync(PluginContext context, AwsLambdaConfig config, ILogger logger)
    {
        var payload = config.AwsgatewayCompatible ? await AwsLambdaGatewayEvent.BuildAsync(context, config, logger)
            : config.ForwardsRequest ? await ForwardedAsync(context, config, logger)
            : await MergedArgumentsAsync(context);
        return AwsLambdaJson.Encode(payload, emptyArraysAsObjects: false);
    }

    private static async ValueTask<JsonNode> MergedArgumentsAsync(PluginContext context)
    {
        var query = LuaArgs.ToJson(context.Request.GetQuery());
        var body = (await context.Request.GetBodyAsync()).Value;
        if (body is JsonArray array && query.Count == 0)
        {
            return array.Count == 0 ? new JsonObject() : array;
        }

        var merged = query;
        if (body is JsonObject fields)
        {
            foreach (var (name, value) in fields)
            {
                merged[name] = value?.DeepClone();
            }
        }
        else if (body is JsonArray items)
        {
            for (var index = 0; index < items.Count; index++)
            {
                merged[(index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)] = items[index]?.DeepClone();
            }
        }

        return merged;
    }

    private static async ValueTask<JsonObject> ForwardedAsync(PluginContext context, AwsLambdaConfig config, ILogger logger)
    {
        var payload = new JsonObject();
        if (config.ForwardRequestMethod)
        {
            payload["request_method"] = context.Request.Method;
        }

        if (config.ForwardRequestHeaders)
        {
            payload["request_headers"] = AwsLambdaRequestHeaders.Read(context);
        }

        if (config.ForwardRequestUri)
        {
            payload["request_uri"] = PathWithQuery(context);
            payload["request_uri_args"] = LuaArgs.ToJson(context.Request.GetQuery());
        }

        if (config.ForwardRequestBody)
        {
            await AddBodyAsync(payload, context, config, logger);
        }

        return payload;
    }

    private static async ValueTask AddBodyAsync(JsonObject payload, PluginContext context, AwsLambdaConfig config, ILogger logger)
    {
        var contentType = context.Request.GetHeader(ContentTypeHeader);
        var raw = await AwsLambdaRequestBody.ReadAsync(context, config.SkipLargeBodies, logger);
        var rawText = raw is null ? null : Encoding.UTF8.GetString(raw);
        var parsed = await context.Request.GetBodyAsync();
        var args = parsed.Value?.DeepClone();
        if (parsed.Error is { } error && error.Contains(ContentTypeError, StringComparison.Ordinal))
        {
            args = new JsonObject();
            if ((contentType is null || !_rawContentTypes.Contains(contentType)) && config.Base64EncodeBody)
            {
                rawText = AwsLambdaRequestBody.Base64(raw);
                payload["request_body_base64"] = true;
            }
        }

        payload["request_body"] = rawText;
        payload["request_body_args"] = args;
        RemoveNulls(payload);
    }

    private static void RemoveNulls(JsonObject payload)
    {
        foreach (var name in new[] { "request_body", "request_body_args" })
        {
            if (payload[name] is null)
            {
                payload.Remove(name);
            }
        }
    }

    private static string PathWithQuery(PluginContext context) =>
        context.Http.Features.Get<IHttpRequestFeature>()?.RawTarget ?? context.Request.RawPath;
}

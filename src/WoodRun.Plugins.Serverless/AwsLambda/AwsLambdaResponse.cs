using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaResponse
{
    private const int BadGateway = 502;
    private const string FunctionErrorHeader = "X-Amz-Function-Error";
    private const string UnhandledError = "Unhandled";
    private const string ContentTypeHeader = "Content-Type";
    private const string ContentLengthHeader = "Content-Length";
    private const string JsonContentType = "application/json; charset=utf-8";
    private const string Http2ViaPrefix = "2 ";

    public static void Exit(PluginContext context, AwsLambdaConfig config, AwsLambdaInvocation invocation, PluginServices services, ILogger logger)
    {
        var headers = invocation.Headers;
        headers.RemoveIgnoringCase(ContentLengthHeader);
        headers.RemoveHopByHop();
        var content = invocation.Content;
        int? status = null;
        if (config.IsProxyIntegration)
        {
            var extracted = AwsLambdaProxyResponseReader.Extract(content);
            if (extracted.Response is not { } proxy)
            {
                AwsLambdaLog.ProxyResponseInvalid(logger, extracted.Error!);
                context.Response.ExitJson(BadGateway, new JsonObject { ["message"] = "Bad Gateway", ["error"] = "could not JSON decode Lambda function response: " + extracted.Error });
                return;
            }

            status = proxy.Status;
            headers = headers.MergedWith(proxy.Headers);
            content = AwsLambdaContent.FromText(proxy.Body);
        }

        status ??= config.UnhandledStatus is { } unhandled && IsText(headers.FindIgnoringCase(FunctionErrorHeader), UnhandledError) ? unhandled : invocation.Status;
        headers = headers.MergedWith(null);
        if (services.ViaHeaderEnabled)
        {
            headers.AppendVia(Http2ViaPrefix + services.ServerToken, ignoreCase: false);
        }

        var legacy = config.EmptyArraysMode == AwsLambdaSchema.LegacyEmptyArrays && AwsLambdaJson.IsJsonContentType(FirstText(headers.FindExact(ContentTypeHeader)));
        Send(context, status.Value, content, headers.ToExitHeaders(), legacy);
    }

    private static void Send(PluginContext context, int status, AwsLambdaContent content, IReadOnlyList<KeyValuePair<string, string>> headers, bool legacy)
    {
        switch (content.Kind)
        {
            case AwsLambdaContentKind.Nil:
                context.Response.Exit(status, null, headers);
                break;
            case AwsLambdaContentKind.Text:
                context.Response.ExitRaw(status, content.Text!, headers);
                break;
            case AwsLambdaContentKind.Table:
                var json = Encoding.UTF8.GetBytes(AwsLambdaJson.Encode(content.Json, emptyArraysAsObjects: legacy));
                context.Response.ExitRaw(status, json, HasContentType(headers) ? headers : [.. headers, new(ContentTypeHeader, JsonContentType)]);
                break;
            default:
                throw new InvalidOperationException("body must be a nil, string or table");
        }
    }

    private static bool HasContentType(IReadOnlyList<KeyValuePair<string, string>> headers)
    {
        foreach (var (name, _) in headers)
        {
            if (string.Equals(name, ContentTypeHeader, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string? FirstText(JsonNode? value) => value switch
    {
        JsonArray { Count: > 0 } array => FirstText(array[0]),
        JsonValue text when text.GetValueKind() == JsonValueKind.String => text.GetValue<string>(),
        _ => null,
    };

    private static bool IsText(JsonNode? value, string expected) =>
        value is JsonValue text && text.GetValueKind() == JsonValueKind.String && text.GetValue<string>() == expected;
}

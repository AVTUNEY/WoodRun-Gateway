using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using WoodRun.Pdk.Aws;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal static class AzureFunctionsRequest
{
    private const string FunctionKeyHeader = "x-functions-key";
    private const string ClientIdHeader = "x-functions-clientid";

    private static readonly HashSet<string> _skippedHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "host", "content-length", "transfer-encoding", "connection", "keep-alive", "proxy-connection", "upgrade", "te", "expect",
    };

    public static async ValueTask<HttpRequestMessage> BuildAsync(PluginContext context, AzureFunctionsConfig config, Uri baseUri)
    {
        var query = "?" + EncodeArgs(LuaArgs.ToJson(context.Request.GetQuery()));
        var body = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        var message = new HttpRequestMessage(new HttpMethod(context.Request.Method), new Uri(baseUri, AzureFunctionsPath.Build(config.Routeprefix, config.Functionname) + query))
        {
            Version = HttpVersion.Version11,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        if (body.Length > 0)
        {
            message.Content = new ByteArrayContent(body);
        }

        foreach (var (name, values) in context.Request.Headers)
        {
            var lower = name.ToLowerInvariant();
            if (!_skippedHeaders.Contains(lower) && lower is not (FunctionKeyHeader or ClientIdHeader))
            {
                AddHeader(message, lower, [.. values]);
            }
        }

        AddConfigured(message, FunctionKeyHeader, config.Apikey);
        AddConfigured(message, ClientIdHeader, config.Clientid);
        return message;
    }

    private static void AddConfigured(HttpRequestMessage message, string name, string? value)
    {
        if (value is not null)
        {
            AddHeader(message, name, [value]);
        }
    }

    private static void AddHeader(HttpRequestMessage message, string name, string?[] values)
    {
        if (message.Headers.TryAddWithoutValidation(name, values))
        {
            return;
        }

        message.Content ??= new ByteArrayContent([]);
        message.Content.Headers.TryAddWithoutValidation(name, values);
    }

    private static string EncodeArgs(JsonObject args)
    {
        var parts = new List<string>();
        foreach (var (name, value) in args)
        {
            foreach (var item in Items(value))
            {
                if (item is JsonValue text && text.GetValueKind() == JsonValueKind.String)
                {
                    parts.Add(AwsUriEncoding.EncodeUnreserved(name) + "=" + AwsUriEncoding.EncodeUnreserved(text.GetValue<string>()));
                }
                else if (item is JsonValue flag && flag.GetValueKind() == JsonValueKind.True)
                {
                    parts.Add(AwsUriEncoding.EncodeUnreserved(name));
                }
            }
        }

        return string.Join('&', parts);
    }

    private static JsonArray Items(JsonNode? value) => value is JsonArray array ? array : [value?.DeepClone()];
}

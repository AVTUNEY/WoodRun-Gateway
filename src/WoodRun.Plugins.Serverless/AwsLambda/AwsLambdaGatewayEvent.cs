using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Requests;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaGatewayEvent
{
    private const string EventVersion = "1.0";
    private const string UserAgentHeader = "user-agent";

    public static async ValueTask<JsonObject> BuildAsync(PluginContext context, AwsLambdaConfig config, ILogger logger)
    {
        var (headers, multiValueHeaders) = SplitMultiValues(AwsLambdaRequestHeaders.Read(context));
        var (query, multiValueQuery) = SplitMultiValues(LuaArgs.ToJson(context.Request.GetQuery()));
        var body = await AwsLambdaRequestBody.ReadAsync(context, config.SkipLargeBodies, logger);
        var encodeBody = config.Base64EncodeBody;
        var path = Path(context);
        var request = new JsonObject
        {
            ["version"] = EventVersion,
            ["path"] = path,
            ["httpMethod"] = context.Request.Method,
            ["headers"] = headers,
            ["multiValueHeaders"] = multiValueHeaders,
            ["pathParameters"] = PathParameters(context.UriCaptures),
            ["queryStringParameters"] = query,
            ["multiValueQueryStringParameters"] = multiValueQuery,
        };
        if (encodeBody || body is not null)
        {
            request["body"] = encodeBody ? AwsLambdaRequestBody.Base64(body) : System.Text.Encoding.UTF8.GetString(body!);
        }

        request["isBase64Encoded"] = encodeBody;
        request["requestContext"] = RequestContext(context, path, headers[UserAgentHeader]?.DeepClone());
        return request;
    }

    private static (JsonObject Single, JsonObject Multiple) SplitMultiValues(JsonObject values)
    {
        var single = new JsonObject();
        var multiple = new JsonObject();
        foreach (var (name, value) in values)
        {
            if (value is JsonArray array)
            {
                single[name] = array[0]?.DeepClone();
                multiple[name] = array.DeepClone();
            }
            else
            {
                single[name] = value?.DeepClone();
                multiple[name] = new JsonArray(value?.DeepClone());
            }
        }

        return (single, multiple);
    }

    private static JsonObject PathParameters(IReadOnlyDictionary<string, string>? captures)
    {
        var parameters = new JsonObject();
        foreach (var (name, value) in captures ?? new Dictionary<string, string>())
        {
            if (!name.All(char.IsAsciiDigit))
            {
                parameters[name] = value;
            }
        }

        return parameters;
    }

    private static string Path(PluginContext context)
    {
        var uri = context.UpstreamUri ?? context.Request.RawPath;
        var query = uri.IndexOf('?', StringComparison.Ordinal);
        return query < 0 ? uri : uri[..query];
    }

    private static JsonObject RequestContext(PluginContext context, string path, JsonNode? userAgent)
    {
        var domainName = context.Request.Host.ToLowerInvariant();
        var dot = domainName.IndexOf('.', StringComparison.Ordinal);
        var identity = new JsonObject();
        if (context.Http.Connection.RemoteIpAddress is { } address)
        {
            identity["sourceIp"] = AwsLambdaAddresses.Text(address);
        }

        if (userAgent is not null)
        {
            identity["userAgent"] = userAgent;
        }

        var started = DateTimeOffset.FromUnixTimeMilliseconds(context.Log.StartedAtMilliseconds);
        return new JsonObject
        {
            ["path"] = path,
            ["protocol"] = Protocol(context.Http.Request.Protocol),
            ["httpMethod"] = context.Request.Method,
            ["domainName"] = domainName,
            ["domainPrefix"] = dot < 0 ? domainName : domainName[..dot],
            ["identity"] = identity,
            ["requestId"] = context.RequestId,
            ["requestTime"] = started.ToString("dd'/'MMM'/'yyyy':'HH':'mm':'ss '+0000'", CultureInfo.InvariantCulture),
            ["requestTimeEpoch"] = (double)context.Log.StartedAtMilliseconds,
            ["resourcePath"] = path,
        };
    }

    private static string Protocol(string protocol) => protocol switch
    {
        _ when HttpProtocol.IsHttp10(protocol) => "HTTP/1",
        _ when HttpProtocol.IsHttp2(protocol) => "HTTP/2",
        _ when HttpProtocol.IsHttp3(protocol) => "HTTP/3",
        _ => "HTTP/1.1",
    };
}

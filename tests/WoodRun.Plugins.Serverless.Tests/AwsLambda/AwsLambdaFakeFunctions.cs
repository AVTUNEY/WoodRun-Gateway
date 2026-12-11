using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal static class AwsLambdaFakeFunctions
{
    private const string Json = "application/json";

    public static Func<AwsLambdaFakeService, HttpContext, Task>? Reply(string path, HttpContext context) => Name(path) switch
    {
        "functionWithBadJSON" => static (_, http) => WriteAsync(http, "{\"foo\":\"bar\"", null, extraLength: 1),
        "functionWithNoResponse" => static (_, http) => EmptyAsync(http),
        "functionWithBase64EncodedResponse" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"body\": \"dGVzdA==\", \"isBase64Encoded\": true}", Json),
        "functionWithNotBase64EncodedResponse" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"body\": \"dGVzdA=\", \"isBase64Encoded\": false}", Json),
        "functionWithIllegalBase64EncodedResponse" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"body\": \"dGVzdA=\", \"isBase64Encoded\": \"abc\"}", null),
        "functionWithMultiValueHeadersResponse" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"headers\": { \"Age\": \"3600\"}, \"multiValueHeaders\": {\"Access-Control-Allow-Origin\": [\"site1.com\", \"site2.com\"]}}", Json),
        "functionEcho" => static (_, http) => EchoAsync(http),
        "functionWithTransferEncodingHeader" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"headers\": { \"Transfer-Encoding\": \"chunked\", \"transfer-encoding\": \"chunked\"}}", null),
        "functionWithLatency" => static (service, http) => LatencyAsync(service, http),
        "functionWithEmptyArray" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"testbody\": [], \"isBase64Encoded\": false}", Json),
        "functionWithArrayCTypeInMVHAndEmptyArray" => static (_, http) => WriteAsync(http, "{\"statusCode\": 200, \"isBase64Encoded\": true, \"body\": \"eyJrZXkiOiAidmFsdWUiLCAia2V5MiI6IFtdfQ==\", \"headers\": {}, \"multiValueHeaders\": {\"Content-Type\": [\"application/json+test\"]}}", Json),
        _ => null,
    };

    private static string Name(string path) => path.Split('/')[3];

    private static async Task LatencyAsync(AwsLambdaFakeService service, HttpContext context)
    {
        await Task.Delay(service.FunctionLatency, context.RequestAborted);
        await WriteAsync(context, "{\"statusCodge\": 200, \"body\": \"dGVzdA=\", \"isBase64Encoded\": false}", null);
    }

    private static Task EmptyAsync(HttpContext context)
    {
        context.Response.ContentLength = 0;
        return Task.CompletedTask;
    }

    private static async Task WriteAsync(HttpContext context, string body, string? contentType, int extraLength = 0)
    {
        if (contentType is not null)
        {
            context.Response.ContentType = contentType;
        }

        if (extraLength > 0)
        {
            context.Response.ContentLength = System.Text.Encoding.UTF8.GetByteCount(body) + extraLength;
        }

        await context.Response.WriteAsync(body + "\n", context.RequestAborted);
    }

    private static async Task EchoAsync(HttpContext context)
    {
        var headers = new JsonObject();
        foreach (var (name, values) in context.Request.Headers)
        {
            headers[name.ToLowerInvariant()] = values.ToString();
        }

        var echo = new JsonObject
        {
            ["headers"] = headers,
            ["vars"] = new JsonObject { ["scheme"] = context.Request.Scheme, ["uri"] = context.Request.Path.Value, ["request_method"] = context.Request.Method },
        };
        context.Response.ContentType = Json;
        await context.Response.WriteAsync(echo.ToJsonString(), context.RequestAborted);
    }
}

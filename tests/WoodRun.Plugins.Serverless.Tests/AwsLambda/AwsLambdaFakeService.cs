using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal sealed partial class AwsLambdaFakeService : IAsyncDisposable
{
    private static readonly TimeSpan _networkLatency = TimeSpan.FromMilliseconds(200);

    private readonly ServerlessKestrel _server;

    private AwsLambdaFakeService(ServerlessKestrel server) => _server = server;

    public int Port => _server.Port;

    public ConcurrentQueue<AwsLambdaRecordedInvocation> Invocations { get; } = new();

    public TimeSpan FunctionLatency { get; init; } = TimeSpan.FromSeconds(2);

    public static async Task<AwsLambdaFakeService> StartAsync(bool tls = true)
    {
        AwsLambdaFakeService? service = null;
        var server = await ServerlessKestrel.StartAsync(context => service!.HandleAsync(context), tls);
        service = new AwsLambdaFakeService(server);
        return service;
    }

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    private async Task HandleAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        if (!InvocationPath().IsMatch(path))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await Task.Delay(_networkLatency, context.RequestAborted);
        using var buffer = new MemoryStream();
        await context.Request.Body.CopyToAsync(buffer, context.RequestAborted);
        var body = Encoding.UTF8.GetString(buffer.ToArray());
        Invocations.Enqueue(new AwsLambdaRecordedInvocation(context.Request.Method, path, context.Request.QueryString.Value ?? "", Headers(context.Request), body));
        var invocationType = context.Request.Headers["X-Amz-Invocation-Type"].ToString();
        var status = invocationType switch
        {
            "Event" => StatusCodes.Status202Accepted,
            "DryRun" => StatusCodes.Status204NoContent,
            _ => StatusCodes.Status200OK,
        };
        await SayAsync(context, path, status is StatusCodes.Status200OK ? body : null, status);
    }

    private async Task SayAsync(HttpContext context, string path, string? result, int status)
    {
        var response = context.Response;
        response.Headers["x-amzn-RequestId"] = "foo";
        if (path.Contains("functionWithUnhandledError", StringComparison.Ordinal))
        {
            response.Headers["X-Amz-Function-Error"] = "Unhandled";
        }

        response.StatusCode = status;
        if (AwsLambdaFakeFunctions.Reply(path, context) is { } reply)
        {
            await reply(this, context);
            return;
        }

        if (result is not null)
        {
            response.ContentLength = Encoding.UTF8.GetByteCount(result) + 1;
            await response.WriteAsync(result + "\n", context.RequestAborted);
            return;
        }

        response.ContentLength = 0;
    }

    private static Dictionary<string, string> Headers(HttpRequest request)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, values) in request.Headers)
        {
            headers[name] = values.ToString();
        }

        headers["x-woodrun-test-scheme"] = request.Scheme;
        headers["x-woodrun-test-port"] = request.HttpContext.Connection.LocalPort.ToString(CultureInfo.InvariantCulture);
        return headers;
    }

    [GeneratedRegex("^/2015-03-31/functions/(?:[^/])*/invocations$")]
    private static partial Regex InvocationPath();
}

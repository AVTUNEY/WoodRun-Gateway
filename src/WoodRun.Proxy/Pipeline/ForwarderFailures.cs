using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Connections;
using Yarp.ReverseProxy.Forwarder;

namespace WoodRun.Proxy.Pipeline;

internal static class ForwarderFailures
{
    public static int StatusFor(HttpContext context, ForwarderError error)
    {
        var exception = context.Features.Get<IForwarderErrorFeature>()?.Exception;
        if (error == ForwarderError.RequestTimedOut || IsTimeout(exception, context))
        {
            return StatusCodes.Status504GatewayTimeout;
        }

        return StatusCodes.Status502BadGateway;
    }

    public static bool IsRetryable(HttpContext context, ForwarderError error)
    {
        if (error is ForwarderError.RequestCanceled or ForwarderError.RequestBodyCanceled || context.RequestAborted.IsCancellationRequested)
        {
            return false;
        }

        if (IsConnectFailure(context.Features.Get<IForwarderErrorFeature>()?.Exception))
        {
            return true;
        }

        var request = context.Request;
        var bodiless = request.ContentLength is null or 0 && !request.Headers.ContainsKey("Transfer-Encoding");
        return bodiless && (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsPut(request.Method)
            || HttpMethods.IsDelete(request.Method) || HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method));
    }

    private static bool IsConnectFailure(Exception? exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is UpstreamTimeoutException { Kind: UpstreamTimeoutKind.Connect } or System.Net.Sockets.SocketException
                or HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError })
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsTimeout(Exception? exception, HttpContext context)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is UpstreamTimeoutException || (current is OperationCanceledException && !context.RequestAborted.IsCancellationRequested))
            {
                return true;
            }
        }

        return false;
    }
}

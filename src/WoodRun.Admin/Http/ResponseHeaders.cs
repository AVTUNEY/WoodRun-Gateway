using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace WoodRun.Admin.Http;

internal sealed class ResponseHeaders(ResponseHeaderOptions options, TimeProvider time)
{
    public const string AllowOrigin = "Access-Control-Allow-Origin";
    public const string AllowCredentials = "Access-Control-Allow-Credentials";
    public const string AllowHeaders = "Access-Control-Allow-Headers";
    public const string RequestHeaders = "Access-Control-Request-Headers";
    public const string LatencyHeader = "X-WoodRun-Admin-Latency";

    private const string AnyOrigin = "*";
    private const string True = "true";

    public Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var started = time.GetTimestamp();
        var requestId = Guid.NewGuid().ToString("N");
        context.Items[AdminResponse.RequestIdItem] = requestId;
        if (options.Cors)
        {
            AddCorsHeaders(context);
        }

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers[options.RequestIdHeader] = requestId;
            var elapsed = (long)time.GetElapsedTime(started).TotalMilliseconds;
            headers[LatencyHeader] = elapsed.ToString(CultureInfo.InvariantCulture);
            headers.Server = options.ServerToken;
            return Task.CompletedTask;
        });
        return next(context);
    }

    private void AddCorsHeaders(HttpContext context)
    {
        var requestOrigin = context.Request.Headers.Origin.ToString();
        var allowed = options.AllowedOrigins;
        string origin;
        if (allowed.Count > 0)
        {
            origin = allowed.Contains(requestOrigin, StringComparer.Ordinal) ? requestOrigin : allowed[0];
        }
        else
        {
            origin = requestOrigin.Length > 0 ? requestOrigin : AnyOrigin;
        }

        var headers = context.Response.Headers;
        headers[AllowOrigin] = origin;
        headers[AllowCredentials] = True;
        if (HttpMethods.IsOptions(context.Request.Method) && context.Request.Headers[RequestHeaders].Count > 0)
        {
            headers[AllowHeaders] = context.Request.Headers[RequestHeaders];
        }
    }
}

using System.Net;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Serverless.AzureFunctions;

internal sealed class AzureFunctionsPlugin(AzureFunctionsConfig config, HttpMessageInvoker invoker, PluginServices services, ILogger logger) : IPluginHandler, IAccessPhase
{
    private const int UnexpectedErrorStatus = 500;
    private const int HttpsPort = 443;
    private const int HttpPort = 80;
    private const double DefaultTimeoutMilliseconds = 60000;
    private const string Http2ViaPrefix = "2 ";

    private readonly Uri? _baseUri = Uri.TryCreate(BaseUri(config), UriKind.Absolute, out var parsed) ? parsed : null;

    public async ValueTask AccessAsync(PluginContext context)
    {
        if (_baseUri is null)
        {
            Fail(context, "bad uri: " + BaseUri(config));
            return;
        }

        using var request = await AzureFunctionsRequest.BuildAsync(context, config, _baseUri);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(context.Http.RequestAborted);
        timeout.CancelAfter(TimeSpan.FromMilliseconds(config.Timeout ?? DefaultTimeoutMilliseconds));
        try
        {
            using var response = await invoker.SendAsync(request, timeout.Token);
            var body = HasBody(response.StatusCode, request.Method) ? await response.Content.ReadAsByteArrayAsync(timeout.Token) : null;
            Exit(context, response, body);
        }
        catch (HttpRequestException exception)
        {
            Fail(context, exception.Message);
        }
        catch (OperationCanceledException) when (!context.Http.RequestAborted.IsCancellationRequested)
        {
            Fail(context, "timeout");
        }
    }

    private void Exit(PluginContext context, HttpResponseMessage response, byte[]? body)
    {
        var headers = ServerlessResponseHeaders.From(response);
        headers.RemoveHopByHop();
        if (services.ViaHeaderEnabled)
        {
            headers.AppendVia(Http2ViaPrefix + services.ServerToken, ignoreCase: true);
        }

        var exitHeaders = headers.ToExitHeaders();
        if (body is null)
        {
            context.Response.Exit((int)response.StatusCode, null, exitHeaders);
            return;
        }

        context.Response.ExitRaw((int)response.StatusCode, body, exitHeaders);
    }

    private void Fail(PluginContext context, string error)
    {
        AzureFunctionsLog.RequestFailed(logger, error);
        context.Response.ExitJson(UnexpectedErrorStatus, new JsonObject { ["message"] = "An unexpected error occurred" });
    }

    private static string BaseUri(AzureFunctionsConfig config) =>
        (config.Https ? "https" : "http") + "://" + config.Appname + "." + config.Hostdomain + ":" + (config.Https ? HttpsPort : HttpPort).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static bool HasBody(HttpStatusCode status, HttpMethod method) =>
        status is not (HttpStatusCode.NoContent or HttpStatusCode.NotModified) && (int)status >= 200 && method != HttpMethod.Head;
}

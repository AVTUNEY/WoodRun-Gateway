using System.Globalization;
using Microsoft.AspNetCore.Connections.Features;

namespace WoodRun.Spikes.ConnectOverride.Echo;

internal static class EchoEndpoints
{
    private const string Sleep = "sleep";
    private const string StallBody = "stall-body";
    private const string Drip = "drip";

    public static async Task HandleAsync(HttpContext context)
    {
        var segments = (context.Request.Path.Value ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);
        var action = segments.Length > 0 ? segments[0] : string.Empty;
        var delay = TimeSpan.FromMilliseconds(segments.Length > 1 ? int.Parse(segments[1], CultureInfo.InvariantCulture) : 0);
        WriteEchoHeaders(context);
        if (action is Sleep or StallBody)
        {
            await DelayAsync(delay, context.RequestAborted);
        }

        if (action is Drip)
        {
            await context.Response.WriteAsync("first-chunk;", context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
            await DelayAsync(delay, context.RequestAborted);
        }

        if (!context.RequestAborted.IsCancellationRequested)
        {
            await context.Response.WriteAsync("ok", context.RequestAborted);
        }
    }

    private static async Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        await Task.Delay(delay, cancellationToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    private static void WriteEchoHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers[EchoHeaders.Sni] = ReceivedSni(context);
        headers[EchoHeaders.Host] = context.Request.Headers.Host.ToString();
        headers[EchoHeaders.Connection] = context.Connection.Id;
        headers[EchoHeaders.Port] = context.Connection.LocalPort.ToString(CultureInfo.InvariantCulture);
        headers[EchoHeaders.Protocol] = context.Request.Protocol;
    }

    private static string ReceivedSni(HttpContext context)
    {
        var items = context.Features.Get<IConnectionItemsFeature>()?.Items;
        if (items is null || !items.TryGetValue(EchoHeaders.SniItemKey, out var value) || value is not string sni)
        {
            return EchoHeaders.PlainConnection;
        }

        return sni.Length == 0 ? EchoHeaders.NoSni : sni;
    }
}

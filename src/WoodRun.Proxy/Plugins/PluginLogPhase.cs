using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using WoodRun.Proxy.Pipeline;

namespace WoodRun.Proxy.Plugins;

internal static class PluginLogPhase
{
    public static async Task RunAsync(ProxyExchange exchange, PluginRun run)
    {
        await TryCompleteAsync(exchange.Context.Response);
        run.EndBodyFilter();
        RequestLogs.Fill(exchange, run.Context.Log);
        run.Log();
    }

    private static async Task<bool> TryCompleteAsync(HttpResponse response)
    {
        try
        {
            await response.CompleteAsync();
            return true;
        }
        catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidOperationException)
        {
            return false;
        }
    }
}

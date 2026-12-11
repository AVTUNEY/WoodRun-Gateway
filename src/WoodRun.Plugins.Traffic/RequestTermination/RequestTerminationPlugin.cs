using System.Text.Json.Nodes;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.RequestTermination;

internal sealed class RequestTerminationPlugin(RequestTerminationConfig config, PluginServices services) : IPluginHandler, IAccessPhase
{
    private const string ContentTypeHeader = "Content-Type";

    private static readonly Dictionary<int, string> _defaultMessages = new()
    {
        [401] = "Unauthorized",
        [404] = "Not found",
        [405] = "Method not allowed",
        [500] = "An unexpected error occurred",
        [502] = "Bad Gateway",
        [503] = "Service unavailable",
    };

    private readonly string? _message = config.Message ?? _defaultMessages.GetValueOrDefault(config.StatusCode);

    public async ValueTask AccessAsync(PluginContext context)
    {
        if (config.Trigger is { } trigger && !IsTriggered(context, trigger))
        {
            return;
        }

        if (config.Echo)
        {
            context.Response.ExitJson(config.StatusCode, await RequestTerminationEcho.BuildAsync(context, _message, services));
            return;
        }

        if (config.Body is { } body)
        {
            context.Response.Exit(config.StatusCode, body, config.ContentType is { } type ? [new(ContentTypeHeader, type)] : null);
            return;
        }

        if (_message is null)
        {
            context.Response.Exit(config.StatusCode);
            return;
        }

        context.Response.ExitJson(config.StatusCode, new JsonObject { ["message"] = _message });
    }

    private static bool IsTriggered(PluginContext context, string trigger) =>
        context.Request.GetHeaderValues(trigger).Count > 0 || !context.Request.GetQueryArgument(trigger).IsMissing;
}

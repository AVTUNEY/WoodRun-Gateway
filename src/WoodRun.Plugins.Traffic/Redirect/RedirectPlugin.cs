using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.Redirect;

internal sealed class RedirectPlugin(RedirectConfig config) : IPluginHandler, IAccessPhase
{
    private const string Body = "redirecting";

    private readonly Uri? _location = config.KeepIncomingPath && Uri.TryCreate(config.Location, UriKind.Absolute, out var parsed) ? parsed : null;

    public ValueTask AccessAsync(PluginContext context)
    {
        var location = _location is null
            ? config.Location
            : RedirectLocation.WithIncomingPath(_location, context.Request.Path, context.Request.RawQuery);
        context.Response.Exit(config.StatusCode, Body, [new("Location", location)]);
        return ValueTask.CompletedTask;
    }
}

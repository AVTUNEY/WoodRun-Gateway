using System.Text;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Host.Tests.Plugins;

internal sealed class UpperPlugin : IPluginHandler, IHeaderFilterPhase, IBodyFilterPhase
{
    public void HeaderFilter(PluginContext context) => context.Response.ClearHeader("Content-Length");

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body) =>
        Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(body.Span).ToUpperInvariant());
}

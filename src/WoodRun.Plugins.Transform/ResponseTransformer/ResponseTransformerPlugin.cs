using System.Text;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Transform.ResponseTransformer;

internal sealed class ResponseTransformerPlugin(ResponseTransformerConfig config) : IPluginHandler, IHeaderFilterPhase, IBodyFilterPhase
{
    public void HeaderFilter(PluginContext context) => ResponseHeaders.Apply(context, config);

    public ReadOnlyMemory<byte> FilterBody(PluginContext context, ReadOnlyMemory<byte> body)
    {
        if (!config.TransformsBody || !JsonMediaType.IsJson(context.Response.GetHeader("Content-Type")))
        {
            return body;
        }

        return ResponseJson.Transform(config, Encoding.UTF8.GetString(body.Span)) is { } transformed
            ? Encoding.UTF8.GetBytes(transformed)
            : body;
    }
}

using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Transform.CorrelationId;

internal sealed class CorrelationIdPlugin(CorrelationIdConfig config, CorrelationIdGenerators generators) : IPluginHandler, IAccessPhase, IHeaderFilterPhase
{
    private const string SerializeKey = "correlation_id";

    private readonly string _headerName = config.HeaderName ?? CorrelationIdSchema.DefaultHeaderName;

    public ValueTask AccessAsync(PluginContext context)
    {
        var correlationId = context.Request.GetHeader(_headerName);
        if (string.IsNullOrEmpty(correlationId))
        {
            correlationId = generators.Next(config.Generator, context.Http);
            context.ServiceRequest.SetHeader(_headerName, correlationId);
        }

        context.SetSerializeValue(SerializeKey, correlationId);
        if (config.EchoDownstream)
        {
            context.SetPluginState(this, correlationId);
        }

        return ValueTask.CompletedTask;
    }

    public void HeaderFilter(PluginContext context)
    {
        if (!config.EchoDownstream)
        {
            return;
        }

        var correlationId = context.GetPluginState<string>(this) ?? context.Request.GetHeader(_headerName);
        if (string.IsNullOrEmpty(correlationId))
        {
            correlationId = generators.Next(config.Generator, context.Http);
        }

        context.Response.SetHeader(_headerName, correlationId);
    }
}

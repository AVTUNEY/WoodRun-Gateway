using System.Globalization;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Traffic.RequestSizeLimiting;

internal sealed class RequestSizeLimitingPlugin(RequestSizeLimitingConfig config) : IPluginHandler, IAccessPhase
{
    private const string Exceeded = "Request size limit exceeded";
    private const string Continue = "100-continue";

    private readonly double? _allowedBytes = config.AllowedPayloadSize * config.SizeUnit switch
    {
        RequestSizeLimitingSchema.Kilobytes => 1024,
        RequestSizeLimitingSchema.Bytes => 1,
        _ => 1048576,
    };

    public async ValueTask AccessAsync(PluginContext context)
    {
        var request = context.Request;
        var lengths = request.GetHeaderValues("Content-Length");
        if (lengths.Count == 1 && double.TryParse(lengths[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var length))
        {
            Check(context, length);
            return;
        }

        if (config.RequireContentLength && request.GetHeader("Transfer-Encoding") != "chunked")
        {
            context.Response.Error(411, "A valid Content-Length header is required");
            return;
        }

        Check(context, (await request.GetRawBodyAsync(context.Http.RequestAborted)).Length);
    }

    private void Check(PluginContext context, double length)
    {
        var allowed = _allowedBytes ?? throw new InvalidOperationException("allowed_payload_size is not set");
        if (length <= allowed)
        {
            return;
        }

        var expect = context.Request.GetHeader("Expect");
        var status = expect is not null && expect.ToLowerInvariant().Trim() == Continue ? 417 : 413;
        context.Response.Error(status, Exceeded);
    }
}

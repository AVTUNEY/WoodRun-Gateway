using System.Text;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Transform.StandardWebhooks;

internal sealed class StandardWebhooksPlugin(StandardWebhooksConfig config, TimeProvider time) : IPluginHandler, IAccessPhase
{
    private const string IdHeader = "webhook-id";
    private const string SignatureHeader = "webhook-signature";
    private const string TimestampHeader = "webhook-timestamp";
    private const int BadRequestStatus = 400;
    private const double MillisecondsPerSecond = 1000;

    private readonly byte[] _secret = Encoding.UTF8.GetBytes(config.SecretV1);

    public ValueTask AccessAsync(PluginContext context)
    {
        var request = context.Request;
        var id = request.GetHeader(IdHeader);
        var signature = request.GetHeader(SignatureHeader);
        var timestampText = request.GetHeader(TimestampHeader);
        if (id is null || signature is null || timestampText is null)
        {
            Reject(context);
            return ValueTask.CompletedTask;
        }

        var timestamp = StandardWebhooksTimestamp.Parse(timestampText);
        if (NowSeconds() - timestamp > config.ToleranceSecond)
        {
            Reject(context);
            return ValueTask.CompletedTask;
        }

        return VerifyBodyAsync(context, id, signature, timestamp);
    }

    private async ValueTask VerifyBodyAsync(PluginContext context, string id, string signature, double timestamp)
    {
        var body = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        if (body.Length == 0 || !StandardWebhooksSignature.Matches(signature, _secret, id, timestamp, body))
        {
            Reject(context);
        }
    }

    private double NowSeconds() => time.GetUtcNow().ToUnixTimeMilliseconds() / MillisecondsPerSecond;

    private static void Reject(PluginContext context) => context.Response.Error(BadRequestStatus);
}

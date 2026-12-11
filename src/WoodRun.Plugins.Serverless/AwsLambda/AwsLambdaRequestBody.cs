using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal static class AwsLambdaRequestBody
{
    public const int ClientBodyBufferSize = 8192;

    public static async ValueTask<byte[]?> ReadAsync(PluginContext context, bool skipLargeBodies, ILogger logger)
    {
        var body = await context.Request.GetRawBodyAsync(context.Http.RequestAborted);
        if (body.Length == 0)
        {
            return null;
        }

        if (body.Length > ClientBodyBufferSize && skipLargeBodies)
        {
            AwsLambdaLog.BodyBufferedToDisk(logger);
            return null;
        }

        return body;
    }

    public static string Base64(byte[]? body) => Convert.ToBase64String(body ?? []);
}

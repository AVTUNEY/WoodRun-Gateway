using Microsoft.Extensions.Logging;
using WoodRun.Pdk.Context;
using WoodRun.Pdk.Plugins;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed class AwsLambdaPlugin(AwsLambdaConfig config, AwsLambdaClients clients, PluginServices services, ILogger logger) : IPluginHandler, IAccessPhase
{
    private const int MinimumErrorStatus = 400;

    private readonly string _clientKey = AwsLambdaClientKey.For(config);

    public async ValueTask AccessAsync(PluginContext context)
    {
        var started = services.TimeProvider.GetTimestamp();
        var region = config.AwsRegion ?? clients.EnvironmentRegion ?? throw new AwsLambdaInvocationException("no region specified");
        var client = clients.For(_clientKey, config, region);
        var payload = await AwsLambdaPayload.BuildAsync(context, config, logger);
        AwsLambdaInvocation invocation;
        try
        {
            invocation = await client.InvokeAsync(config, payload, context.Http.RequestAborted);
        }
        finally
        {
            context.Log.RecordPluginWaitingTime((long)services.TimeProvider.GetElapsedTime(started).TotalMilliseconds);
        }

        if (invocation.Status >= MinimumErrorStatus)
        {
            throw new AwsLambdaInvocationException(ErrorMessage(invocation.Content));
        }

        AwsLambdaResponse.Exit(context, config, invocation, services, logger);
    }

    private static string ErrorMessage(AwsLambdaContent content) =>
        content.Json is System.Text.Json.Nodes.JsonObject table && table["Message"] is { } message ? message.ToJsonString() : "nil";
}

using System.Net;
using WoodRun.Plugins.Serverless.Tests.Support;

namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

internal sealed class AwsLambdaHarness : IAsyncDisposable
{
    private AwsLambdaHarness(AwsLambdaFakeService lambda, ServerlessGateway gateway)
    {
        Lambda = lambda;
        Gateway = gateway;
    }

    public AwsLambdaFakeService Lambda { get; }

    public ServerlessGateway Gateway { get; }

    public HttpClient Proxy => Gateway.Proxy;

    public static ServerlessFakeDns Dns() => new ServerlessFakeDns()
        .Map("lambda.us-east-1.amazonaws.com", IPAddress.Loopback)
        .Map("custom.lambda.endpoint", IPAddress.Loopback);

    public static async Task<AwsLambdaHarness> StartAsync(Func<int, string> config, IReadOnlyDictionary<string, string>? environment = null, ServerlessFakeDns? dns = null)
    {
        var lambda = await AwsLambdaFakeService.StartAsync();
        var gateway = await ServerlessGateway.StartAsync(config(lambda.Port), (dns ?? Dns()).Network(), environment is null ? null : ServerlessEnvironments.With(environment));
        return new AwsLambdaHarness(lambda, gateway);
    }

    public async ValueTask DisposeAsync()
    {
        await Gateway.DisposeAsync();
        await Lambda.DisposeAsync();
    }
}

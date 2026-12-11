using System.Collections.Concurrent;
using WoodRun.Pdk.Aws;

namespace WoodRun.Plugins.Serverless.AwsLambda;

internal sealed class AwsLambdaClients(AwsCredentialSources sources)
{
    private const int Capacity = 1000;
    private const string LambdaHostPrefix = "lambda.";
    private const string LambdaHostSuffix = ".amazonaws.com";

    private readonly ConcurrentDictionary<string, Lazy<AwsLambdaClient>> _clients = new(StringComparer.Ordinal);
    private readonly Lazy<IAwsCredentialSource> _defaultChain = new(sources.DefaultChain);

    public string? EnvironmentRegion { get; } = sources.Environment.Region;

    public AwsLambdaClient For(string key, AwsLambdaConfig config, string region)
    {
        if (_clients.Count >= Capacity && !_clients.ContainsKey(key))
        {
            _clients.Clear();
        }

        return _clients.GetOrAdd(key, static (_, state) => new Lazy<AwsLambdaClient>(() => state.Clients.Create(state.Config, state.Region)), (Clients: this, Config: config, Region: region)).Value;
    }

    private AwsLambdaClient Create(AwsLambdaConfig config, string region)
    {
        var tls = !config.DisableHttps;
        var host = config.Host ?? LambdaHostPrefix + region + LambdaHostSuffix;
        var endpoint = new AwsEndpoint(tls, host, config.Port ?? AwsEndpoint.DefaultPort(tls: true), region);
        var invoker = sources.Invoker(verifyTls: false, config.Keepalive, config.ProxyUrl);
        return new AwsLambdaClient(endpoint, new AwsHttpSender(invoker, sources.Time), Credentials(config, region), TimeSpan.FromMilliseconds(config.Timeout));
    }

    private IAwsCredentialSource Credentials(AwsLambdaConfig config, string region)
    {
        var credentials = config.AwsKey is { } accessKey ? sources.Static(accessKey, config.AwsSecret)
            : config.ProxyUrl is { } proxy && sources.HasWebIdentity ? sources.WebIdentity(region, proxy, verifyTls: false)
            : _defaultChain.Value;
        return config.AwsAssumeRoleArn is { } roleArn
            ? sources.AssumeRole(credentials, region, config.AwsStsEndpointUrl, config.ProxyUrl, roleArn, config.AwsRoleSessionName)
            : credentials;
    }
}

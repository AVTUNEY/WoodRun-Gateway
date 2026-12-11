namespace WoodRun.Pdk.Aws;

public sealed class AwsCredentialSources(AwsEnvironment environment, AwsNetwork network, TimeProvider time)
{
    private const double MetadataKeepaliveMilliseconds = 60000;

    public AwsEnvironment Environment { get; } = environment;

    public TimeProvider Time { get; } = time;

    public bool HasWebIdentity => AwsWebIdentityCredentials.IsConfigured(Environment);

    public IAwsCredentialSource DefaultChain() =>
        Cached(new AwsCredentialChain([.. DefaultProviders().Select(Cached)]));

    public IAwsCredentialSource Static(string accessKeyId, string? secretAccessKey) =>
        Cached(new AwsStaticCredentials(accessKeyId, secretAccessKey, Time));

    public IAwsCredentialSource WebIdentity(string? region, string? proxyUrl, bool verifyTls) =>
        Sts(region, null, proxyUrl, verifyTls, null) is { } sts
            ? Cached(new AwsWebIdentityCredentials(Environment, sts))
            : Cached(new AwsFailingCredentials(StsError(region, null)));

    public IAwsCredentialSource AssumeRole(IAwsCredentialSource master, string region, string? endpoint, string? proxyUrl, string roleArn, string sessionName) =>
        Sts(region, endpoint, proxyUrl, verifyTls: false, master) is { } sts
            ? Cached(new AwsAssumeRoleCredentials(sts, roleArn, sessionName))
            : Cached(new AwsFailingCredentials(StsError(region, endpoint)));

    public HttpMessageInvoker Invoker(bool verifyTls, double keepaliveMilliseconds, string? proxyUrl) =>
        network.CreateInvoker(verifyTls, keepaliveMilliseconds, proxyUrl);

    private IEnumerable<IAwsCredentialSource> DefaultProviders()
    {
        var metadata = Invoker(verifyTls: true, MetadataKeepaliveMilliseconds, null);
        yield return new AwsEnvironmentCredentials(Environment, "AWS", Time);
        yield return new AwsEnvironmentCredentials(Environment, "AMAZON", Time);
        yield return new AwsSharedFileCredentials(Environment, Time);
        yield return new AwsContainerCredentials(Environment, metadata);
        if (AwsWebIdentityCredentials.IsConfigured(Environment))
        {
            yield return WebIdentity(Environment.Region, null, verifyTls: true);
        }

        if (!Environment.IsInstanceMetadataDisabled)
        {
            yield return new AwsInstanceMetadataCredentials(metadata);
        }
    }

    private AwsStsClient? Sts(string? region, string? endpoint, string? proxyUrl, bool verifyTls, IAwsCredentialSource? master)
    {
        var (resolved, _) = AwsStsEndpoints.Resolve(region, endpoint, Environment.UsesRegionalStsEndpoints);
        return resolved is null ? null : new AwsStsClient(resolved, new AwsHttpSender(Invoker(verifyTls, MetadataKeepaliveMilliseconds, proxyUrl), Time), master);
    }

    private string StsError(string? region, string? endpoint) =>
        AwsStsEndpoints.Resolve(region, endpoint, Environment.UsesRegionalStsEndpoints).Error ?? "";

    private AwsCredentialCache Cached(IAwsCredentialSource source) => new(source, Time);
}

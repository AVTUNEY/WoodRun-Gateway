using WoodRun.Llm.Schemas;
using WoodRun.Pdk.Aws;

namespace WoodRun.Llm.Drivers.Bedrock;

internal sealed class BedrockIdentities
{
    private const string MissingRegion = "AWS region not specified anywhere";
    private const string AccessKeyVariable = "AWS_ACCESS_KEY_ID";
    private const string SecretKeyVariable = "AWS_SECRET_ACCESS_KEY";

    private readonly AwsEnvironment _environment;
    private readonly AwsCredentialSources _sources;
    private readonly Lazy<IAwsCredentialSource> _defaultChain;

    public BedrockIdentities(AwsEnvironment environment, TimeProvider time)
    {
        _environment = environment;
        _sources = new AwsCredentialSources(environment, AwsNetwork.Default, time);
        _defaultChain = new Lazy<IAwsCredentialSource>(_sources.DefaultChain);
    }

    public LlmIdentityResult Create(LlmConfig config)
    {
        if ((config.Model.Options?.Bedrock?.AwsRegion ?? _environment.Region) is not { } region)
        {
            return new LlmIdentityResult(null, MissingRegion);
        }

        var accessKey = config.Auth?.AwsAccessKeyId ?? _environment.Get(AccessKeyVariable);
        var secretKey = config.Auth?.AwsSecretAccessKey ?? _environment.Get(SecretKeyVariable);
        var credentials = accessKey is not null && secretKey is not null ? _sources.Static(accessKey, secretKey) : _defaultChain.Value;
        return new LlmIdentityResult(new BedrockIdentity(region, credentials), null);
    }
}

using WoodRun.Pdk.Aws;

namespace WoodRun.Llm.Drivers.Bedrock;

public sealed class BedrockIdentity(string region, IAwsCredentialSource credentials) : ILlmIdentity
{
    public string Region { get; } = region;

    public IAwsCredentialSource Credentials { get; } = credentials;
}

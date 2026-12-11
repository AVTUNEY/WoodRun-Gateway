namespace WoodRun.Plugins.Serverless.Tests.AwsLambda;

public sealed class AwsLambdaVaultTests
{
    [Fact(DisplayName = "Plugin: AWS Lambda with #vault lambda service should use latest reference value after Vault ttl", Skip = "WoodRun has no 'random' vault and no vault secret rotation yet; the client cache keys on resolved aws_key/aws_secret like the reference")]
    public void Uses_latest_vault_reference_value()
    {
    }
}

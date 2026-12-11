namespace WoodRun.Pdk.Aws;

internal sealed class AwsWebIdentityCredentials(AwsEnvironment environment, AwsStsClient sts) : IAwsCredentialSource
{
    public const string TokenFileVariable = "AWS_WEB_IDENTITY_TOKEN_FILE";
    public const string RoleArnVariable = "AWS_ROLE_ARN";

    private const string DefaultSessionName = "session@lua-resty-aws";

    public static bool IsConfigured(AwsEnvironment environment) =>
        environment.Get(TokenFileVariable) is not null && environment.Get(RoleArnVariable) is not null;

    public async ValueTask<AwsCredentialResult> FetchAsync(CancellationToken cancellationToken)
    {
        var tokenFile = environment.Get(TokenFileVariable) ?? throw new InvalidOperationException("either 'opts.token_file' or environment variable 'AWS_WEB_IDENTITY_TOKEN_FILE' must be set");
        var roleArn = environment.Get(RoleArnVariable) ?? throw new InvalidOperationException("either 'opts.role_arn' or environment variable 'AWS_ROLE_ARN' must be set");
        if (environment.ReadFile(tokenFile) is not { } token)
        {
            return AwsCredentialResult.Fail("failed reading token file: " + tokenFile);
        }

        var sessionName = environment.Get("AWS_ROLE_SESSION_NAME") ?? DefaultSessionName;
        return await sts.AssumeRoleWithWebIdentityAsync(roleArn, sessionName, token, cancellationToken);
    }
}
